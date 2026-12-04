using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;
using static SellerPlatform.Models.FulfillmentStatus;

namespace SellerPlatform.Services;

public enum OrderActionOutcome { Changed, Unchanged, NotFound, Rejected }
public record OrderActionResult(OrderActionOutcome Outcome, string Message = "");

public class OrderService(
    CloneEbayDbContext db, IDbContextFactory<CloneEbayDbContext> factory,
    IMemoryCache cache, ILogger<OrderService> logger)
{
    private const int PageSize = 10;

    internal static IQueryable<OrderItemViewModel> SellerOrders(CloneEbayDbContext context, int sellerId) =>
        from order in context.OrderTables.AsNoTracking()
        let items = order.OrderItems.Where(i => i.Product != null && i.Product.SellerId == sellerId)
        where items.Any()
        let mixed = order.OrderItems.Any(i => i.Product == null || i.Product.SellerId != sellerId)
        let parcelStatus = order.ShippingInfos.Where(s => s.SellerId == sellerId).Select(s => s.Status).FirstOrDefault()
        select new OrderItemViewModel
        {
            OrderId = order.Id,
            BuyerName = order.Buyer!.Username ?? "Khách",
            OrderDate = order.OrderDate,
            TotalPrice = mixed ? items.Sum(i => (i.Quantity ?? 0) * (i.UnitPrice ?? 0)) : order.TotalPrice,
            Status = (mixed ? parcelStatus ?? order.Status : order.Status) ?? Pending,
            ItemCount = items.Sum(i => i.Quantity ?? 0)
        };

    public async Task<OrderListViewModel> GetListAsync(int sellerId, int page, string? statusFilter, string? search)
    {
        var query = SellerOrders(db, sellerId);
        if (!string.IsNullOrEmpty(statusFilter))
            query = query.Where(o => o.Status == statusFilter);
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
            query = int.TryParse(search.TrimStart('#'), out var id)
                ? query.Where(o => o.OrderId == id)
                : query.Where(o => o.BuyerName.Contains(search));

        var count = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(count / (double)PageSize);
        page = Math.Clamp(page, 1, Math.Max(1, totalPages));

        return new OrderListViewModel
        {
            Orders = await query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.OrderId)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Page = page, TotalPages = totalPages, TotalCount = count,
            StatusFilter = statusFilter, SearchTerm = search
        };
    }

    private static IQueryable<OrderTable> OwnedBy(IQueryable<OrderTable> query, int sellerId) =>
        query.Where(o => o.OrderItems.Any(i => i.Product != null && i.Product.SellerId == sellerId));

    // A legacy, order-wide waybill can be attributed to a shop only for a single-shop order.
    private static ShippingInfo? FindParcel(OrderTable order, int sellerId, bool mixed) =>
        order.ShippingInfos.Where(s => s.SellerId == sellerId || (!mixed && s.SellerId == null))
            .OrderByDescending(s => s.SellerId == sellerId)
            .ThenByDescending(s => !string.IsNullOrWhiteSpace(s.TrackingNumber)).ThenBy(s => s.Id)
            .FirstOrDefault();

    private static bool HasDeliveryAddress(Address? address) =>
        !string.IsNullOrWhiteSpace(address?.Street) && !string.IsNullOrWhiteSpace(address.City);

    private static string StatusOf(OrderTable order, ShippingInfo? parcel, bool mixed) =>
        (mixed ? parcel?.Status ?? order.Status : order.Status) ?? Pending;

    public async Task<OrderDetailViewModel?> GetDetailAsync(int orderId, int sellerId)
    {
        var order = await OwnedBy(db.OrderTables.AsNoTracking(), sellerId)
            .Include(o => o.Buyer).Include(o => o.Address).Include(o => o.Payments)
            .Include(o => o.ShippingInfos).Include(o => o.OrderItems).ThenInclude(i => i.Product)
            .AsSplitQuery().SingleOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return null;

        var mixed = order.OrderItems.Any(i => i.Product?.SellerId != sellerId);
        var parcel = FindParcel(order, sellerId, mixed);
        var items = order.OrderItems.Where(i => i.Product?.SellerId == sellerId).OrderBy(i => i.Id)
            .Select(i => new OrderProductItem
            {
                ProductTitle = i.Product?.Title ?? "Sản phẩm",
                ImageUrl = i.Product?.Images?.Split(';', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(),
                Quantity = i.Quantity ?? 0, UnitPrice = i.UnitPrice ?? 0
            }).ToList();
        var address = order.Address;
        var payment = order.Payments.OrderByDescending(p => p.Id).FirstOrDefault();

        return new OrderDetailViewModel
        {
            OrderId = order.Id, BuyerName = order.Buyer?.Username ?? "Khách", BuyerEmail = order.Buyer?.Email,
            Recipient = address?.FullName, Phone = address?.Phone, HasDeliveryAddress = HasDeliveryAddress(address),
            ShippingAddress = address == null ? null : string.Join(", ",
                new[] { address.Street, address.State, address.City, address.Country }
                    .Where(v => !string.IsNullOrWhiteSpace(v)).Distinct()),
            OrderDate = order.OrderDate, TotalPrice = mixed ? items.Sum(i => i.Subtotal) : order.TotalPrice,
            Status = StatusOf(order, parcel, mixed), PaymentMethod = payment?.Method, PaymentStatus = payment?.Status,
            TrackingNumber = parcel?.TrackingNumber, Carrier = parcel?.Carrier, Items = items,
            History = await History(db.OrderStatusHistory.Where(h => h.OrderId == orderId && h.SellerId == sellerId),
                includeNotes: true).ToListAsync()
        };
    }

    private static IQueryable<OrderHistoryEntry> History(IQueryable<OrderStatusChange> query, bool includeNotes) =>
        query.AsNoTracking().OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id)
            .Select(h => new OrderHistoryEntry
            {
                OrderId = h.OrderId, SellerName = h.Seller.Username ?? "Người bán",
                FromStatus = h.FromStatus, ToStatus = h.ToStatus, Note = includeNotes ? h.Note : null,
                ChangedAt = h.ChangedAt
            });

    public async Task<BuyerOrderUpdates> GetBuyerUpdatesAsync(int buyerId, int page)
    {
        var query = db.OrderStatusHistory.Where(h => h.Order.BuyerId == buyerId && h.FromStatus != h.ToStatus);
        var totalPages = (int)Math.Ceiling(await query.CountAsync() / (double)PageSize);
        page = Math.Clamp(page, 1, Math.Max(1, totalPages));
        var entries = await History(query, includeNotes: false).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
        return new BuyerOrderUpdates(entries, page, totalPages);
    }

    public Task<OrderActionResult> UpdateStatusAsync(int orderId, int sellerId, string? newStatus, string? note) =>
        ChangeAsync(orderId, sellerId, newStatus?.Trim() ?? "", note?.Trim());

    public Task<OrderActionResult> PrepareLabelAsync(int orderId, int sellerId) =>
        ChangeAsync(orderId, sellerId, null, null);

    private async Task<OrderActionResult> ChangeAsync(int orderId, int sellerId, string? target, string? note)
    {
        var result = await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            // A new context per retry also handles an unknown commit result without replaying a transition.
            await using var attempt = await factory.CreateDbContextAsync();
            await using var transaction = await attempt.Database.BeginTransactionAsync();
            var locked = attempt.OrderTables.FromSqlInterpolated(
                $"SELECT * FROM dbo.OrderTable WITH (UPDLOCK, HOLDLOCK) WHERE id = {orderId}");
            var order = await OwnedBy(locked, sellerId).Include(o => o.ShippingInfos).Include(o => o.Address)
                .Include(o => o.OrderItems).ThenInclude(i => i.Product).AsSplitQuery().SingleOrDefaultAsync();
            if (order == null) return new OrderActionResult(OrderActionOutcome.NotFound);

            var owners = order.OrderItems.Select(i => i.Product?.SellerId).Distinct().ToList();
            var mixed = owners.Count > 1;
            var parcel = FindParcel(order, sellerId, mixed);
            var current = StatusOf(order, parcel, mixed);
            if (target == current || (target == null && HasLabel(current) && !string.IsNullOrWhiteSpace(parcel?.TrackingNumber)))
                return new OrderActionResult(OrderActionOutcome.Unchanged, "Thông tin đơn hàng đã được lưu.");
            if (target == null ? !HasLabel(current) : !Next(current).Contains(target))
                return new OrderActionResult(OrderActionOutcome.Rejected, "Thao tác không phù hợp với trạng thái hiện tại.");
            if (note?.Length > 500)
                return new OrderActionResult(OrderActionOutcome.Rejected, "Ghi chú tối đa 500 ký tự.");
            if ((target is null or Confirmed or Shipping) && !HasDeliveryAddress(order.Address))
                return new OrderActionResult(OrderActionOutcome.Rejected, "Đơn hàng thiếu địa chỉ nhận để lập phiếu vận chuyển.");

            // Snapshot other shops' starting states before changing the aggregate on a legacy mixed order.
            if (mixed)
            {
                foreach (var owner in owners.OfType<int>().Where(id => id != sellerId))
                    if (!order.ShippingInfos.Any(s => s.SellerId == owner))
                        order.ShippingInfos.Add(new ShippingInfo { SellerId = owner, Status = order.Status ?? Pending });
            }

            if (parcel == null)
            {
                parcel = new ShippingInfo();
                order.ShippingInfos.Add(parcel);
            }
            parcel.SellerId = sellerId;
            if (string.IsNullOrWhiteSpace(parcel.TrackingNumber))
                parcel.TrackingNumber = $"SIM-{order.Id:D6}-{sellerId:D4}";
            if (string.IsNullOrWhiteSpace(parcel.Carrier))
                parcel.Carrier = "SellerHub Express (giả lập)";
            parcel.Status = target ?? current;
            if (target != null)
                order.Status = mixed
                    ? Overall(owners.Select(id => id.HasValue
                        ? FindParcel(order, id.Value, true)?.Status ?? current : order.Status ?? Pending).ToList())
                    : target;

            attempt.OrderStatusHistory.Add(new OrderStatusChange
            {
                OrderId = order.Id, SellerId = sellerId, FromStatus = current, ToStatus = target ?? current,
                Note = target == null ? "Bổ sung phiếu vận chuyển." : string.IsNullOrWhiteSpace(note) ? null : note,
                ChangedAt = DateTimeOffset.UtcNow
            });
            await attempt.SaveChangesAsync();
            await transaction.CommitAsync();
            return new OrderActionResult(OrderActionOutcome.Changed,
                target == null ? "Đã tạo phiếu vận chuyển." : $"Đã cập nhật đơn hàng sang trạng thái {Label(target).ToLowerInvariant()}.");
        });

        if (result.Outcome == OrderActionOutcome.Changed)
        {
            cache.Remove($"dashboard_{sellerId}");
            logger.LogInformation("Order {OrderId}, seller {SellerId}, action {Action}", orderId, sellerId, target ?? "PrepareLabel");
        }
        return result;
    }
}
