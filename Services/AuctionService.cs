using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

/// <summary>
/// Nghiệp vụ Đấu giá theo chuẩn eBay:
///   - Proxy Bidding: hệ thống tự động đặt lệnh tăng giá đến mức tối đa của buyer
///   - Shill Bidding Prevention: seller không được đặt giá cho sản phẩm của mình
///   - Bước giá tối thiểu (Bid Increment): tránh bid tăng thêm 1₫
/// </summary>
public class AuctionService
{
    private readonly CloneEbayDbContext _db;

    public AuctionService(CloneEbayDbContext db) => _db = db;

    // ── Danh sách đấu giá của seller ──────────────────────────────────────────
    public async Task<AuctionListViewModel> GetSellerAuctionsAsync(int sellerId, int page)
    {
        const int pageSize = 15;

        var query = _db.Products
            .Include(p => p.Bids)
            .Where(p => p.SellerId == sellerId && p.IsAuction == true);

        var total = await query.CountAsync();
        var products = await query
            .OrderByDescending(p => p.AuctionEndTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new AuctionListViewModel
        {
            Auctions = products.Select(p =>
            {
                var currentBid = p.Bids.Any() ? p.Bids.Max(b => b.Amount ?? 0) : (decimal?)null;
                return new AuctionItemViewModel
                {
                    ProductId        = p.Id,
                    ProductTitle     = p.IsHidden ? p.Title!.Substring(5) : (p.Title ?? ""),
                    ProductImage     = GetFirstImage(p.Images),
                    StartPrice       = p.StartPrice ?? 0,
                    ReservePrice     = p.ReservePrice,
                    CurrentBid       = currentBid,
                    BidCount         = p.Bids.Count,
                    AuctionEndTime   = p.AuctionEndTime,
                    IsActive         = p.AuctionEndTime.HasValue && p.AuctionEndTime.Value > DateTime.UtcNow,
                    ReserveMet       = !p.ReservePrice.HasValue || currentBid >= p.ReservePrice
                };
            }).ToList(),
            Page       = page,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            TotalCount = total
        };
    }

    // ── Chi tiết đấu giá (lịch sử bid) ───────────────────────────────────────
    public async Task<AuctionBidViewModel?> GetAuctionDetailAsync(int productId, int sellerId)
    {
        var product = await _db.Products
            .Include(p => p.Bids)
                .ThenInclude(b => b.Bidder)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId && p.IsAuction == true);

        if (product == null) return null;

        var bids = product.Bids
            .OrderByDescending(b => b.Amount)
            .ToList();

        var currentBid = bids.Any() ? bids.First().Amount ?? 0 : (product.StartPrice ?? 0);

        return new AuctionBidViewModel
        {
            ProductId      = product.Id,
            ProductTitle   = product.IsHidden ? product.Title!.Substring(5) : (product.Title ?? ""),
            StartPrice     = product.StartPrice ?? 0,
            CurrentBid     = bids.Any() ? bids.First().Amount : null,
            MinNextBid     = currentBid + CalcIncrement(currentBid),
            AuctionEndTime = product.AuctionEndTime,
            IsActive       = product.AuctionEndTime.HasValue && product.AuctionEndTime.Value > DateTime.UtcNow,
            BidHistory     = bids.Select(b => new BidHistoryRow
            {
                BidderName = b.Bidder?.Username ?? "Ẩn danh",
                Amount     = b.Amount ?? 0,
                IsProxy    = b.MaxAmount.HasValue && b.Amount < b.MaxAmount,
                BidTime    = b.BidTime
            }).ToList()
        };
    }

    // ── Đặt giá (Proxy Bidding) ───────────────────────────────────────────────
    public async Task<(bool success, string? error, decimal? newCurrentBid)> PlaceBidAsync(
        int productId, int bidderId, decimal maxAmount)
    {
        var product = await _db.Products
            .Include(p => p.Bids)
            .FirstOrDefaultAsync(p => p.Id == productId && p.IsAuction == true);

        if (product == null)
            return (false, "Sản phẩm đấu giá không tồn tại.", null);

        // Shill Bidding: seller không được tự đặt giá
        if (product.SellerId == bidderId)
            return (false, "Người bán không được đặt giá cho sản phẩm của mình (Shill Bidding).", null);

        if (product.AuctionEndTime.HasValue && product.AuctionEndTime.Value <= DateTime.UtcNow)
            return (false, "Phiên đấu giá đã kết thúc.", null);

        var startPrice = product.StartPrice ?? 0;
        var currentBid = product.Bids.Any() ? product.Bids.Max(b => b.Amount ?? 0) : startPrice - CalcIncrement(startPrice);
        var minBid = currentBid + CalcIncrement(currentBid);

        if (maxAmount < minBid)
            return (false, $"Giá tối thiểu cần đặt là {minBid:N0} ₫.", null);

        // Proxy Bidding: so sánh với max bid của người dẫn đầu hiện tại
        var leadingBid = product.Bids
            .OrderByDescending(b => b.MaxAmount ?? b.Amount ?? 0)
            .FirstOrDefault();

        decimal actualBid;
        if (leadingBid == null)
        {
            // Chưa có ai bid — đặt ở mức startPrice
            actualBid = startPrice;
        }
        else
        {
            var leaderMax = leadingBid.MaxAmount ?? leadingBid.Amount ?? 0;
            if (maxAmount <= leaderMax)
            {
                // Người dẫn đầu auto-tăng lên vừa đủ để thắng
                var autoIncrease = currentBid + CalcIncrement(currentBid);
                actualBid = Math.Min(maxAmount + CalcIncrement(maxAmount), leaderMax);
                return (false, $"Giá tối đa của bạn ({maxAmount:N0} ₫) bị vượt qua bởi người đặt trước. Giá hiện tại là {actualBid:N0} ₫.", actualBid);
            }
            // Người mới thắng — đặt lên vừa đủ trên max của người cũ
            actualBid = leaderMax + CalcIncrement(leaderMax);
        }

        actualBid = Math.Min(actualBid, maxAmount);

        _db.Bids.Add(new Bid
        {
            ProductId = productId,
            BidderId  = bidderId,
            Amount    = actualBid,
            MaxAmount = maxAmount,
            BidTime   = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return (true, null, actualBid);
    }

    // ── Bước giá tối thiểu theo chuẩn eBay ───────────────────────────────────
    public static decimal CalcIncrement(decimal currentBid) => currentBid switch
    {
        < 1_000      => 100,
        < 10_000     => 500,
        < 100_000    => 1_000,
        < 1_000_000  => 5_000,
        < 10_000_000 => 50_000,
        _            => 100_000
    };

    private static string? GetFirstImage(string? images) =>
        string.IsNullOrEmpty(images) ? null : images.Split(';').FirstOrDefault();
}
