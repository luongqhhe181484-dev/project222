using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;
using static SellerPlatform.Models.FulfillmentStatus;

namespace SellerPlatform.Services;

public enum OrderActionOutcome { Changed, Unchanged, NotFound, Rejected, InvalidCode }

public record OrderActionResult(OrderActionOutcome Outcome, string Message = "")
{
    public static OrderActionResult Saved => new(OrderActionOutcome.Unchanged, "Thông tin đơn hàng đã được lưu.");
    public static OrderActionResult Invalid => Reject("Thao tác không phù hợp với trạng thái hiện tại của đơn.");
    public static OrderActionResult Reject(string message) => new(OrderActionOutcome.Rejected, message);
    public static OrderActionResult Change(string description) => new(OrderActionOutcome.Changed, description);
}

public class OrderService(
    CloneEbayDbContext db, IDbContextFactory<CloneEbayDbContext> factory,
    IDashboardService dashboard, ILogger<OrderService> logger)
{
    private const int PageSize = 10;

    internal static IQueryable<OrderItemViewModel> SellerOrders(CloneEbayDbContext context, int sellerId) =>
        from order in context.OrderTables.AsNoTracking()
        let items = order.OrderItems.Where(i => i.Product != null && i.Product.SellerId == sellerId)
        where items.Any()
        let mixed = order.OrderItems.Any(i => i.Product == null || i.Product.SellerId != sellerId)
        let parcel = order.ShippingInfos.Where(s => s.SellerId == sellerId || (!mixed && s.SellerId == null))
            .OrderByDescending(s => s.SellerId == sellerId).ThenByDescending(s => s.TrackingNumber != null)
            .ThenBy(s => s.Id).FirstOrDefault()
        select new OrderItemViewModel
        {
            OrderId = order.Id,
            BuyerName = order.Buyer == null ? "Khách" : order.Buyer.Username ?? "Khách",
            OrderDate = order.OrderDate,
            TotalPrice = mixed ? items.Sum(i => (i.Quantity ?? 0) * (i.UnitPrice ?? 0)) : order.TotalPrice,
            Status = (mixed ? (parcel != null ? parcel.Status : null) ?? order.Status : order.Status) ?? Pending,
            TrackingNumber = parcel != null ? parcel.TrackingNumber : null,
            CancellationPending = parcel != null && parcel.CancellationStatus == "Requested",
            ReturnPending = order.ReturnRequests.Any(r => (r.SellerId == sellerId || (!mixed && r.SellerId == null))
                && (r.Status == "Requested" || r.Status == "Approved" || r.Status == "InTransit")),
            ItemCount = items.Sum(i => i.Quantity ?? 0)
        };

    public async Task<OrderListViewModel> GetListAsync(int sellerId, int page, string? statusFilter, string? search)
    {
        var query = SellerOrders(db, sellerId);
        query = statusFilter switch
        {
            "CancellationRequested" => query.Where(o => o.CancellationPending),
            "ReturnRequested" => query.Where(o => o.ReturnPending),
            null or "" => query,
            _ => query.Where(o => o.Status == statusFilter)
        };
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            int.TryParse(search.TrimStart('#'), out var id);
            query = query.Where(o => o.OrderId == id || o.BuyerName.Contains(search)
                || (o.TrackingNumber != null && o.TrackingNumber.Contains(search)));
        }
        var count = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(count / (double)PageSize);
        page = Math.Clamp(page, 1, Math.Max(1, totalPages));
        return new OrderListViewModel
        {
            Orders = await query.OrderByDescending(o => o.CancellationPending).ThenByDescending(o => o.ReturnPending)
                .ThenByDescending(o => o.OrderDate).ThenByDescending(o => o.OrderId)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Page = page, TotalPages = totalPages, TotalCount = count,
            StatusFilter = statusFilter, SearchTerm = search,
            OutOfStockCancellations = await db.ShippingInfos.CountAsync(s => s.SellerId == sellerId
                && s.Status == Cancelled && s.CancellationReason == "OutOfStock")
        };
    }

    private static IQueryable<OrderTable> OwnedBy(IQueryable<OrderTable> query, int sellerId) =>
        query.Where(o => o.OrderItems.Any(i => i.Product != null && i.Product.SellerId == sellerId));

    private static IQueryable<OrderTable> WithDetails(IQueryable<OrderTable> query) =>
        query.Include(o => o.Address).Include(o => o.Payments).Include(o => o.ShippingInfos)
            .Include(o => o.ReturnRequests).Include(o => o.Disputes)
            .Include(o => o.OrderItems).ThenInclude(i => i.Product).AsSplitQuery();

    public async Task<OrderDetailViewModel?> GetDetailAsync(int orderId, int sellerId)
    {
        var order = await WithDetails(OwnedBy(db.OrderTables.AsNoTracking(), sellerId))
            .Include(o => o.Buyer).SingleOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return null;
        var history = await History(db.OrderStatusHistory.Where(h => h.OrderId == orderId && h.SellerId == sellerId),
            includeNotes: true).ToListAsync();
        return Detail(order, sellerId, history, forBuyer: false);
    }

    public async Task<OrderDetailViewModel?> GetReturnLabelAsync(int orderId, int sellerId, int buyerId)
    {
        var query = OwnedBy(db.OrderTables.AsNoTracking(), sellerId)
            .Where(o => o.Id == orderId && o.BuyerId == buyerId);
        var order = await WithDetails(query).Include(o => o.OrderItems).ThenInclude(i => i.Product)
            .ThenInclude(p => p!.Seller).SingleOrDefaultAsync();
        if (order == null) return null;
        var detail = Detail(order, sellerId, [], forBuyer: true);
        return detail.ReturnStatus is "Approved" or "InTransit" && detail.ReturnTrackingNumber != null
            && detail.ReturnAddress != null ? detail : null;
    }

    private static OrderDetailViewModel Detail(OrderTable order, int sellerId, List<OrderHistoryEntry> history, bool forBuyer)
    {
        var flow = new OrderFulfillment(order, sellerId, DateTimeOffset.UtcNow);
        var parcel = flow.Parcel;
        var items = flow.Items.Select(i => new OrderProductItem
        {
            ProductTitle = i.Product?.Title ?? "Sản phẩm",
            ImageUrl = i.Product?.Images?.Split(';', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(),
            Quantity = i.Quantity ?? 0, UnitPrice = i.UnitPrice ?? 0
        }).ToList();
        var address = flow.ValidAddress && !flow.Pickup && !flow.ViaCenter && string.IsNullOrWhiteSpace(parcel.LabelAddress)
            ? order.Address : null;
        return new OrderDetailViewModel
        {
            OrderId = order.Id, SellerId = sellerId, SellerName = flow.Items[0].Product?.Seller?.Username,
            BuyerName = order.Buyer?.Username ?? "Khách", BuyerEmail = flow.ViaCenter ? null : order.Buyer?.Email,
            Route = parcel.Route, Recipient = parcel.LabelRecipient ?? address?.FullName, Phone = parcel.LabelPhone ?? address?.Phone,
            HasDeliveryAddress = flow.ValidAddress,
            ShippingAddress = address == null ? parcel.LabelAddress : OrderFulfillment.FormatAddress(address),
            OrderDate = order.OrderDate, TotalPrice = items.Count == order.OrderItems.Count
                ? order.TotalPrice : items.Sum(i => i.Subtotal),
            Status = flow.Status, PaymentMethod = flow.Payment?.Method, PaymentStatus = flow.PaymentLabel,
            TrackingNumber = parcel.TrackingNumber, Carrier = parcel.Carrier, EstimatedArrival = parcel.EstimatedArrival,
            Pickup = flow.Pickup, PickupCode = forBuyer ? parcel.PickupCode : null,
            ShippingFee = flow.Fee, ShippingDiscount = flow.Discount, FulfillmentBlock = flow.FulfillmentBlock,
            CancellationPending = flow.CancellationPending, RespondBy = flow.RespondBy,
            CancellationReason = OrderFulfillment.ReasonLabel(parcel.CancellationReason),
            CanRequestCancellation = flow.CanRequestCancellation, CanCancel = flow.CanCancel,
            CanCancelUnpaid = flow.CanCancelUnpaid, CanReturn = flow.CanReturn, CanChangeMind = flow.CanChangeMind,
            ReturnStatus = flow.Return?.Status, ReturnReason = OrderFulfillment.ReasonLabel(flow.Return?.Reason),
            ReturnTrackingNumber = flow.Return?.TrackingNumber, ReturnAddress = flow.Return?.ReturnAddress,
            RefundStatus = flow.Payment?.ReleaseStatus, Items = items, History = history
        };
    }

    private static IQueryable<OrderHistoryEntry> History(IQueryable<OrderStatusChange> query, bool includeNotes) =>
        query.AsNoTracking().OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id)
            .Select(h => new OrderHistoryEntry
            {
                OrderId = h.OrderId, SellerId = h.SellerId, Description = h.Description,
                FromStatus = h.FromStatus, ToStatus = h.ToStatus, Note = includeNotes ? h.Note : null,
                ChangedAt = h.ChangedAt, Id = h.Id, Unread = !includeNotes && h.BuyerReadAt == null
            });

    private IQueryable<OrderStatusChange> Unread(int buyerId) =>
        db.OrderStatusHistory.Where(h => h.Order.BuyerId == buyerId && h.BuyerReadAt == null);

    public Task<int> CountUnreadAsync(int buyerId) => Unread(buyerId).CountAsync();

    public Task MarkReadAsync(int buyerId, int orderId, int sellerId, int throughId) =>
        Unread(buyerId).Where(h => h.OrderId == orderId && h.SellerId == sellerId && h.Id <= throughId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(h => h.BuyerReadAt, DateTimeOffset.UtcNow));

    public async Task<BuyerOrderUpdates> GetBuyerUpdatesAsync(int buyerId, int page)
    {
        var query = db.OrderTables.AsNoTracking().Where(o => o.BuyerId == buyerId &&
            o.OrderItems.Any(i => i.Product != null && i.Product.SellerId != null));
        var totalPages = (int)Math.Ceiling(await query.CountAsync() / (double)PageSize);
        page = Math.Clamp(page, 1, Math.Max(1, totalPages));
        var orders = await WithDetails(query)
            .Include(o => o.OrderItems).ThenInclude(i => i.Product).ThenInclude(p => p!.Seller)
            .OrderByDescending(o => db.OrderStatusHistory.Where(h => h.OrderId == o.Id)
                .Max(h => (DateTimeOffset?)h.ChangedAt) ?? (DateTimeOffset?)o.OrderDate)
            .ThenByDescending(o => o.Id).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
        var ids = orders.Select(o => o.Id).ToArray();
        var history = await History(db.OrderStatusHistory.Where(h => ids.Contains(h.OrderId)
            && h.Order.BuyerId == buyerId), includeNotes: false).ToListAsync();
        var entries = history.ToLookup(h => (h.OrderId, h.SellerId));
        var parcels = new List<OrderDetailViewModel>();
        foreach (var order in orders)
        {
            foreach (var sellerId in order.OrderItems.Select(i => i.Product?.SellerId).OfType<int>().Distinct())
                parcels.Add(Detail(order, sellerId, entries[(order.Id, sellerId)].ToList(), forBuyer: true));
        }
        return new BuyerOrderUpdates(parcels, page, totalPages);
    }

    public Task<OrderActionResult> UpdateStatusAsync(int orderId, int sellerId, string? newStatus, string? note,
        string? pickupCode = null) =>
        ChangeAsync(orderId, sellerId, flow => flow.Advance(newStatus?.Trim(), pickupCode?.Trim()), note: note);

    public Task<OrderActionResult> PrepareLabelAsync(int orderId, int sellerId) =>
        ChangeAsync(orderId, sellerId, flow => flow.PrepareLabel());

    public Task<OrderActionResult> CancelAsync(int orderId, int sellerId, string? reason, string? note) =>
        ChangeAsync(orderId, sellerId, flow => flow.Cancel(reason), note: note);

    public Task<OrderActionResult> ResolveCancellationAsync(int orderId, int sellerId, bool? accept) =>
        ChangeAsync(orderId, sellerId, flow => flow.ResolveCancellation(accept));

    public Task<OrderActionResult> ReceiveReturnAsync(int orderId, int sellerId) =>
        ChangeAsync(orderId, sellerId, flow => flow.ReceiveReturn());

    public async Task<OrderActionResult> ApproveReturnAsync(int orderId, int sellerId)
    {
        var address = await db.Addresses.AsNoTracking().Where(a => a.UserId == sellerId && a.IsDefault == true)
            .OrderBy(a => a.Id).FirstOrDefaultAsync();
        return await ChangeAsync(orderId, sellerId, flow => flow.ApproveReturn(address));
    }

    public Task<OrderActionResult> BuyerActionAsync(int orderId, int sellerId, int buyerId, string? action, string? reason) =>
        ChangeAsync(orderId, sellerId, flow => action switch
        {
            "RequestCancellation" => flow.RequestCancellation(reason),
            "RequestReturn" => flow.RequestReturn(reason),
            "SendReturn" => flow.SendReturn(),
            _ => OrderActionResult.Invalid
        }, buyerId: buyerId);

    public async Task<OrderActionResult> TrackAsync(string trackingNumber, string status)
    {
        var parcels = await db.ShippingInfos.AsNoTracking()
            .Where(s => s.TrackingNumber == trackingNumber && s.OrderId != null && s.SellerId != null)
            .Select(s => new { s.OrderId, s.SellerId }).Take(2).ToListAsync();
        if (parcels.Count != 1) return new(OrderActionOutcome.NotFound);
        var parcel = parcels[0];
        return await ChangeAsync(parcel.OrderId!.Value, parcel.SellerId!.Value, flow =>
        {
            if (flow.Pickup || flow.Parcel.TrackingNumber != trackingNumber ||
                status is not (AtHub or Inspecting or Rejected or Shipping or Delivered or Failed)) return OrderActionResult.Invalid;
            if (status == Shipping && flow.Status is Delivered or Failed or Returned) return OrderActionResult.Saved;
            if (status == AtHub && flow.Parcel.Route == "International" && flow.Status is Shipping or Delivered or Failed or Returned)
                return OrderActionResult.Saved;
            if (status == Inspecting && flow.Parcel.Route == "Authentication" && flow.Status is Shipping or Rejected or Delivered or Failed or Returned)
                return OrderActionResult.Saved;
            return flow.Advance(status, null, fromCarrier: true);
        });
    }

    private async Task<OrderActionResult> ChangeAsync(int orderId, int sellerId,
        Func<OrderFulfillment, OrderActionResult> change, string? note = null, int? buyerId = null)
    {
        note = note?.Trim();
        if (note?.Length > 500) return OrderActionResult.Reject("Ghi chú tối đa 500 ký tự.");
        var result = await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            // Mỗi lần thử lại dùng một DbContext mới để đọc đúng trạng thái sau một lần commit bị mất kết nối.
            await using var attempt = await factory.CreateDbContextAsync();
            await using var transaction = await attempt.Database.BeginTransactionAsync();
            var locked = attempt.OrderTables.FromSqlInterpolated(
                $"SELECT * FROM dbo.OrderTable WITH (UPDLOCK, HOLDLOCK) WHERE id = {orderId}");
            var query = OwnedBy(locked, sellerId);
            if (buyerId.HasValue) query = query.Where(o => o.BuyerId == buyerId.Value);
            var order = await WithDetails(query).SingleOrDefaultAsync();
            if (order == null) return new OrderActionResult(OrderActionOutcome.NotFound);

            var now = DateTimeOffset.UtcNow;
            var flow = new OrderFulfillment(order, sellerId, now);
            var previous = flow.Status;
            var outcome = change(flow);
            if (outcome.Outcome == OrderActionOutcome.InvalidCode)
            {
                // Lưu số lần thử nhưng không ghi nhận đã bàn giao.
                await attempt.SaveChangesAsync();
                await transaction.CommitAsync();
                return outcome;
            }
            if (outcome.Outcome != OrderActionOutcome.Changed) return outcome;

            flow.ApplyToOrder();
            EscrowService.ApplyFulfillment(order, flow.Payment, previous, flow.Status, now.UtcDateTime);
            attempt.OrderStatusHistory.Add(new OrderStatusChange
            {
                OrderId = order.Id, SellerId = sellerId, FromStatus = previous, ToStatus = flow.Status,
                Note = string.IsNullOrWhiteSpace(note) ? null : note,
                ChangedAt = now, Description = outcome.Message, BuyerReadAt = buyerId.HasValue ? now : null
            });
            await attempt.SaveChangesAsync();
            await transaction.CommitAsync();
            return outcome;
        });

        if (result.Outcome == OrderActionOutcome.Changed)
        {
            dashboard.InvalidateSellerCache(sellerId);
            logger.LogInformation("Order {OrderId}, seller {SellerId}: {Event}", orderId, sellerId, result.Message);
        }
        return result;
    }
}
