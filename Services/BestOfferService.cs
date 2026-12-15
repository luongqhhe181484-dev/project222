using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

/// <summary>
/// Nghiệp vụ Best Offer (Trả giá / Thương lượng) theo chuẩn eBay:
///   Buyer gửi giá đề nghị → Seller xem xét → Accept / Decline / Counter-offer
///   Offer hết hạn sau 48 giờ nếu không được phản hồi
/// </summary>
public class BestOfferService
{
    private const int PageSize = 15;
    private const int OfferTtlHours = 48;
    private readonly CloneEbayDbContext _db;

    public BestOfferService(CloneEbayDbContext db) => _db = db;

    // ── Danh sách offer gửi đến Seller ────────────────────────────────────────
    public async Task<BestOfferListViewModel> GetListAsync(int sellerId, int page, string? statusFilter)
    {
        // Expire pending offers trước khi hiển thị
        await ExpireOldOffersAsync(sellerId);

        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var query = _db.BestOffers
            .Include(o => o.Product)
            .Include(o => o.Buyer)
            .Where(o => o.ProductId != null && sellerProductIds.Contains(o.ProductId.Value));

        if (!string.IsNullOrEmpty(statusFilter))
            query = query.Where(o => o.Status == statusFilter);

        var total = await query.CountAsync();
        var pending = await _db.BestOffers
            .CountAsync(o => o.ProductId != null && sellerProductIds.Contains(o.ProductId.Value)
                          && o.Status == "Pending");

        var offers = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new BestOfferListViewModel
        {
            Offers = offers.Select(o => new BestOfferItemViewModel
            {
                Id            = o.Id,
                ProductId     = o.ProductId ?? 0,
                ProductTitle  = o.Product?.IsHidden == true
                    ? (o.Product.Title!.Substring(5))
                    : (o.Product?.Title ?? ""),
                ProductImage  = GetFirstImage(o.Product?.Images),
                ListedPrice   = o.Product?.Price ?? 0,
                OfferAmount   = o.OfferAmount ?? 0,
                OfferPercent  = o.Product?.Price > 0
                    ? Math.Round((o.OfferAmount ?? 0) / o.Product!.Price!.Value * 100, 1)
                    : 0,
                BuyerName     = o.Buyer?.Username ?? "Khách",
                BuyerNote     = o.BuyerNote,
                Status        = o.Status ?? "Pending",
                CounterAmount = o.CounterAmount,
                SellerNote    = o.SellerNote,
                CreatedAt     = o.CreatedAt,
                ExpiresAt     = o.ExpiresAt,
                IsExpired     = o.IsExpired
            }).ToList(),
            Page         = page,
            TotalPages   = (int)Math.Ceiling(total / (double)PageSize),
            TotalCount   = total,
            PendingCount = pending,
            StatusFilter = statusFilter
        };
    }

    // ── Seller phản hồi offer ─────────────────────────────────────────────────
    public async Task<(bool success, string? error)> RespondAsync(
        int offerId, int sellerId, string action, decimal? counterAmount, string? note)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var offer = await _db.BestOffers
            .Include(o => o.Product)
            .FirstOrDefaultAsync(o => o.Id == offerId
                && o.ProductId != null && sellerProductIds.Contains(o.ProductId.Value));

        if (offer == null)
            return (false, "Không tìm thấy offer thuộc sản phẩm của bạn.");

        if (offer.Status != "Pending")
            return (false, $"Offer này đã được xử lý (trạng thái: {offer.Status}).");

        if (offer.IsExpired)
            return (false, "Offer đã hết hạn, không thể phản hồi.");

        switch (action.ToLower())
        {
            case "accept":
                offer.Status      = "Accepted";
                offer.SellerNote  = note;
                offer.RespondedAt = DateTime.UtcNow;
                break;

            case "decline":
                offer.Status      = "Declined";
                offer.SellerNote  = note;
                offer.RespondedAt = DateTime.UtcNow;
                break;

            case "counter":
                if (!counterAmount.HasValue || counterAmount <= 0)
                    return (false, "Vui lòng nhập giá phản hồi hợp lệ.");
                if (counterAmount >= offer.Product?.Price)
                    return (false, "Giá phản hồi phải thấp hơn giá niêm yết.");
                if (counterAmount <= offer.OfferAmount)
                    return (false, "Giá phản hồi phải cao hơn giá đề nghị của buyer.");

                offer.Status        = "Countered";
                offer.CounterAmount = counterAmount;
                offer.SellerNote    = note;
                offer.RespondedAt   = DateTime.UtcNow;
                break;

            default:
                return (false, "Hành động không hợp lệ.");
        }

        await _db.SaveChangesAsync();
        return (true, null);
    }

    // ── Buyer gửi offer (dùng từ buyer side hoặc demo) ───────────────────────
    public async Task<(bool success, string? error)> SubmitOfferAsync(
        int productId, int buyerId, decimal offerAmount, string? note)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (product == null)
            return (false, "Sản phẩm không tồn tại.");

        if (product.AllowBestOffer != true)
            return (false, "Sản phẩm này không nhận offer.");

        if (product.SellerId == buyerId)
            return (false, "Không thể gửi offer cho sản phẩm của chính mình.");

        if (offerAmount <= 0 || offerAmount >= product.Price)
            return (false, "Giá đề nghị phải lớn hơn 0 và nhỏ hơn giá niêm yết.");

        // Auto-decline nếu dưới ngưỡng tối thiểu
        if (product.MinOfferPercent.HasValue && product.Price > 0)
        {
            var threshold = product.Price.Value * product.MinOfferPercent.Value / 100m;
            if (offerAmount < threshold)
            {
                _db.BestOffers.Add(new BestOffer
                {
                    ProductId   = productId,
                    BuyerId     = buyerId,
                    OfferAmount = offerAmount,
                    Status      = "Declined",
                    SellerNote  = "Tự động từ chối (dưới ngưỡng tối thiểu)",
                    BuyerNote   = note,
                    CreatedAt   = DateTime.UtcNow,
                    ExpiresAt   = DateTime.UtcNow.AddHours(OfferTtlHours),
                    RespondedAt = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();
                return (false, $"Offer của bạn thấp hơn mức tối thiểu ({product.MinOfferPercent}% giá niêm yết) và bị từ chối tự động.");
            }
        }

        // Kiểm tra không có offer Pending đang tồn tại từ cùng buyer cho cùng sản phẩm
        var existing = await _db.BestOffers
            .AnyAsync(o => o.ProductId == productId && o.BuyerId == buyerId && o.Status == "Pending");
        if (existing)
            return (false, "Bạn đã có một offer đang chờ xử lý cho sản phẩm này.");

        _db.BestOffers.Add(new BestOffer
        {
            ProductId   = productId,
            BuyerId     = buyerId,
            OfferAmount = offerAmount,
            Status      = "Pending",
            BuyerNote   = note,
            CreatedAt   = DateTime.UtcNow,
            ExpiresAt   = DateTime.UtcNow.AddHours(OfferTtlHours)
        });

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<int> GetPendingCountAsync(int sellerId)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        return await _db.BestOffers
            .CountAsync(o => o.ProductId != null && sellerProductIds.Contains(o.ProductId.Value)
                          && o.Status == "Pending");
    }

    // ── Expire offers quá 48h ─────────────────────────────────────────────────
    private async Task ExpireOldOffersAsync(int sellerId)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var now = DateTime.UtcNow;
        await _db.BestOffers
            .Where(o => o.Status == "Pending"
                     && o.ExpiresAt < now
                     && o.ProductId != null
                     && sellerProductIds.Contains(o.ProductId.Value))
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "Expired"));
    }

    private static string? GetFirstImage(string? images) =>
        string.IsNullOrEmpty(images) ? null : images.Split(';').FirstOrDefault();
}
