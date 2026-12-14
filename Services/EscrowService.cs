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

    // Cùng giao dịch với kiện hàng. Một Payment dùng chung chỉ được đếm
    // thời gian giữ tiền khi TẤT CẢ cửa hàng đã giao thành công.
    internal static void ApplyFulfillment(OrderTable order, Payment? payment, string previous,
        string current, DateTime utcNow)
    {
        if (payment == null || payment.ReleaseStatus == "Refunded") return;
        if (current is "Cancelled" or "Returned" or "Rejected" && previous != current)
        {
            if (OrderFulfillment.IsPaid(payment) || payment.ReleaseStatus is "Held" or "Frozen" or "Released")
            {
                // Chưa có cổng hoàn tiền. Giữ giao dịch để đối soát, không báo đã hoàn.
                payment.ReleaseStatus = order.Status is "Cancelled" or "Returned" or "Rejected" ? "RefundPending" : "Review";
                payment.HeldUntil = null;
            }
            return;
        }
        if (payment.ReleaseStatus is "RefundPending" or "Review" or "Released") return;
        if (order.ReturnRequests.Any(r => r.Status is "Requested" or "Approved" or "InTransit"))
        {
            if (payment.ReleaseStatus == "Held") payment.ReleaseStatus = "Frozen";
            return;
        }
        if (current == previous || payment.ReleaseStatus == "Frozen") return;
        if (current == "Confirmed" && IsFunded(payment)) payment.ReleaseStatus ??= "Held";
        if (current == "Delivered" && order.Status == "Delivered" && IsFunded(payment))
        {
            payment.ReleaseStatus = "Held";
            payment.HeldUntil = utcNow.AddDays(HoldDays);
        }
    }

    private static bool IsFunded(Payment payment) =>
        payment.ReleaseStatus == "Held" || OrderFulfillment.IsPaid(payment);

    // Gọi mỗi khi Seller vào trang Ví: xử lý tất cả payments đến hạn giải ngân
    public async Task ProcessDueReleasesAsync(int sellerId)
    {
        var now = DateTime.UtcNow;
        var payments = _db.Payments.Where(p => p.Order != null &&
            p.Order.OrderItems.Any(i => i.Product != null && i.Product.SellerId == sellerId));
        var clear = payments.Where(p => p.Order!.Status == "Delivered"
            && !p.Order.Disputes.Any(d => d.Status == "Open" || d.Status == "Pending")
            && !p.Order.ReturnRequests.Any(r => r.Status == "Requested" || r.Status == "Approved" || r.Status == "InTransit"));

        // Điều kiện nằm trong UPDATE để tránh ghi đè lệnh giữ/hoàn tiền đồng thời.
        await payments.Where(p => p.ReleaseStatus == "Held" && p.Order!.Disputes.Any(d => d.Status == "Open" || d.Status == "Pending"))
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.ReleaseStatus, "Frozen"));
        await clear.Where(p => p.ReleaseStatus == "Frozen" && p.Order!.Disputes.Any(d => d.Status == "Resolved"))
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.ReleaseStatus, "Held")
                .SetProperty(p => p.HeldUntil, now.AddDays(1)));
        await clear.Where(p => p.ReleaseStatus == "Held" && p.HeldUntil <= now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.ReleaseStatus, "Released")
                .SetProperty(p => p.ReleasedAt, now));
    }

    // Trả về số dư ví và lịch sử giao dịch của Seller
    public async Task<EscrowBalanceViewModel> GetBalanceAsync(int sellerId)
    {
        await ProcessDueReleasesAsync(sellerId);

        var sellerOrders = OrderService.SellerOrders(_db, sellerId);
        var payments = await (from payment in _db.Payments.AsNoTracking()
            join order in sellerOrders on payment.OrderId equals order.OrderId
            where payment.ReleaseStatus != null
            orderby payment.PaidAt descending
            select new EscrowTransactionRow
            {
                OrderId = order.OrderId, OrderStatus = order.Status,
                Amount = payment.Order!.OrderItems.Any(i => i.Product == null || i.Product.SellerId != sellerId)
                    ? order.TotalPrice ?? 0m : payment.Amount ?? 0m,
                ReleaseStatus = payment.ReleaseStatus!, PaidAt = payment.PaidAt,
                HeldUntil = payment.HeldUntil, ReleasedAt = payment.ReleasedAt
            }).ToListAsync();

        return new EscrowBalanceViewModel
        {
            PendingBalance = payments.Where(p => p.ReleaseStatus == "Held").Sum(p => p.Amount),
            FrozenBalance = payments.Where(p => p.ReleaseStatus is "Frozen" or "Review" or "RefundPending").Sum(p => p.Amount),
            AvailableBalance = payments.Where(p => p.ReleaseStatus == "Released").Sum(p => p.Amount),
            Transactions = payments
        };
    }
}
