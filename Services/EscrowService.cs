using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

/// <summary>
/// Quản lý nghiệp vụ giữ tiền (escrow) theo mô hình eBay:
///   Buyer thanh toán → Held (giữ) → Delivered + 3 ngày → Released (giải ngân cho Seller)
///   Có khiếu nại (Open) → Frozen (đóng băng) → Giải quyết xong → Released
/// </summary>
public class EscrowService
{
    private const int HoldDays = 3;
    private readonly CloneEbayDbContext _db;

    public EscrowService(CloneEbayDbContext db) => _db = db;

    // Gọi khi Order → "Confirmed": buyer đã thanh toán, bắt đầu giữ tiền
    public async Task HoldAsync(int orderId)
    {
        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId);
        if (payment == null || payment.ReleaseStatus != null) return;

        payment.ReleaseStatus = "Held";
        await _db.SaveChangesAsync();
    }

    // Gọi khi Order → "Delivered": bắt đầu đếm ngược 3 ngày trước khi giải ngân
    public async Task StartCountdownAsync(int orderId)
    {
        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId
            && (p.ReleaseStatus == "Held" || p.ReleaseStatus == null));
        if (payment == null) return;

        payment.ReleaseStatus = "Held";
        payment.HeldUntil = DateTime.UtcNow.AddDays(HoldDays);
        await _db.SaveChangesAsync();
    }

    // Gọi mỗi khi Seller vào trang Ví: xử lý tất cả payments đến hạn giải ngân
    public async Task ProcessDueReleasesAsync(int sellerId)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var sellerOrderIds = await _db.OrderItems
            .Where(oi => sellerProductIds.Contains(oi.ProductId ?? 0))
            .Select(oi => oi.OrderId ?? 0)
            .Distinct()
            .ToListAsync();

        if (sellerOrderIds.Count == 0) return;

        // Lấy orderId đang có khiếu nại Open → đóng băng payment
        var openDisputeOrderIds = await _db.Disputes
            .Where(d => d.Status == "Open" && d.OrderId != null && sellerOrderIds.Contains(d.OrderId.Value))
            .Select(d => d.OrderId!.Value)
            .ToListAsync();

        // Lấy orderId khiếu nại đã Resolved → mở đóng băng
        var resolvedDisputeOrderIds = await _db.Disputes
            .Where(d => d.Status == "Resolved" && d.OrderId != null && sellerOrderIds.Contains(d.OrderId.Value))
            .Select(d => d.OrderId!.Value)
            .ToListAsync();

        var payments = await _db.Payments
            .Where(p => p.OrderId != null && sellerOrderIds.Contains(p.OrderId.Value)
                     && p.ReleaseStatus != "Released" && p.ReleaseStatus != "Refunded")
            .ToListAsync();

        var now = DateTime.UtcNow;

        foreach (var p in payments)
        {
            var orderId = p.OrderId!.Value;

            // Khiếu nại open → đóng băng
            if (openDisputeOrderIds.Contains(orderId) && p.ReleaseStatus == "Held")
            {
                p.ReleaseStatus = "Frozen";
                continue;
            }

            // Khiếu nại resolved → bỏ đóng băng, chờ 1 ngày rồi giải ngân
            if (resolvedDisputeOrderIds.Contains(orderId) && p.ReleaseStatus == "Frozen")
            {
                p.ReleaseStatus = "Held";
                p.HeldUntil = now.AddDays(1);
                continue;
            }

            // Đủ điều kiện giải ngân: Held + hết thời gian giữ + không có dispute open
            if (p.ReleaseStatus == "Held"
                && p.HeldUntil.HasValue
                && p.HeldUntil.Value <= now
                && !openDisputeOrderIds.Contains(orderId))
            {
                p.ReleaseStatus = "Released";
                p.ReleasedAt = now;
            }
        }

        await _db.SaveChangesAsync();
    }

    // Trả về số dư ví và lịch sử giao dịch của Seller
    public async Task<EscrowBalanceViewModel> GetBalanceAsync(int sellerId)
    {
        await ProcessDueReleasesAsync(sellerId);

        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var sellerOrderIds = await _db.OrderItems
            .Where(oi => sellerProductIds.Contains(oi.ProductId ?? 0))
            .Select(oi => oi.OrderId ?? 0)
            .Distinct()
            .ToListAsync();

        var payments = await _db.Payments
            .Include(p => p.Order)
            .Where(p => p.OrderId != null && sellerOrderIds.Contains(p.OrderId.Value) && p.ReleaseStatus != null)
            .OrderByDescending(p => p.PaidAt)
            .ToListAsync();

        return new EscrowBalanceViewModel
        {
            PendingBalance  = payments.Where(p => p.ReleaseStatus == "Held").Sum(p => p.Amount ?? 0),
            FrozenBalance   = payments.Where(p => p.ReleaseStatus == "Frozen").Sum(p => p.Amount ?? 0),
            AvailableBalance = payments.Where(p => p.ReleaseStatus == "Released").Sum(p => p.Amount ?? 0),
            Transactions = payments.Select(p => new EscrowTransactionRow
            {
                OrderId       = p.OrderId ?? 0,
                Amount        = p.Amount ?? 0,
                ReleaseStatus = p.ReleaseStatus ?? "Unknown",
                PaidAt        = p.PaidAt,
                HeldUntil     = p.HeldUntil,
                ReleasedAt    = p.ReleasedAt,
                OrderStatus   = p.Order?.Status
            }).ToList()
        };
    }
}
