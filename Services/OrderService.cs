using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class OrderService
{
    private const int PageSize = 10;
    private readonly CloneEbayDbContext _db;

    public OrderService(CloneEbayDbContext db) => _db = db;

    public async Task<OrderListViewModel> GetListAsync(int sellerId, int page, string? statusFilter, string? search)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var orderIdsQuery = _db.OrderItems
            .Where(oi => sellerProductIds.Contains(oi.ProductId ?? 0))
            .Select(oi => oi.OrderId ?? 0)
            .Distinct();

        var query = _db.OrderTables
            .Include(o => o.Buyer)
            .Include(o => o.OrderItems)
            .Where(o => orderIdsQuery.Contains(o.Id));

        if (!string.IsNullOrEmpty(statusFilter))
            query = query.Where(o => o.Status == statusFilter);

        if (!string.IsNullOrWhiteSpace(search))
        {
            if (int.TryParse(search, out var orderId))
                query = query.Where(o => o.Id == orderId);
            else
                query = query.Where(o => o.Buyer != null && o.Buyer.Username != null && o.Buyer.Username.Contains(search));
        }

        var total = await query.CountAsync();
        var orders = await query
            .OrderByDescending(o => o.OrderDate)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new OrderListViewModel
        {
            Orders = orders.Select(o => new OrderItemViewModel
            {
                OrderId = o.Id,
                BuyerName = o.Buyer?.Username ?? "Khách",
                OrderDate = o.OrderDate,
                TotalPrice = o.TotalPrice,
                Status = o.Status ?? "Pending",
                ItemCount = o.OrderItems.Count
            }).ToList(),
            Page = page,
            TotalPages = (int)Math.Ceiling(total / (double)PageSize),
            TotalCount = total,
            StatusFilter = statusFilter,
            SearchTerm = search
        };
    }

    public async Task<OrderDetailViewModel?> GetDetailAsync(int orderId, int sellerId)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var order = await _db.OrderTables
            .Include(o => o.Buyer)
            .Include(o => o.Address)
            .Include(o => o.Payments)
            .Include(o => o.ShippingInfos)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null) return null;

        var hasSellerItems = order.OrderItems.Any(oi => sellerProductIds.Contains(oi.ProductId ?? 0));
        if (!hasSellerItems) return null;

        var payment = order.Payments.FirstOrDefault();
        var shipping = order.ShippingInfos.FirstOrDefault();
        var address = order.Address;

        return new OrderDetailViewModel
        {
            OrderId = order.Id,
            BuyerName = order.Buyer?.Username ?? "Khách",
            BuyerEmail = order.Buyer?.Email,
            OrderDate = order.OrderDate,
            TotalPrice = order.TotalPrice,
            Status = order.Status ?? "Pending",
            ShippingAddress = address != null
                ? $"{address.FullName}, {address.Street}, {address.City}, {address.Country}"
                : null,
            PaymentMethod = payment?.Method,
            PaymentStatus = payment?.Status,
            TrackingNumber = shipping?.TrackingNumber,
            ShippingStatus = shipping?.Status,
            Items = order.OrderItems
                .Where(oi => sellerProductIds.Contains(oi.ProductId ?? 0))
                .Select(oi => new OrderProductItem
                {
                    ProductTitle = oi.Product?.Title ?? "Sản phẩm",
                    ImageUrl = GetFirstImage(oi.Product?.Images),
                    Quantity = oi.Quantity ?? 0,
                    UnitPrice = oi.UnitPrice ?? 0
                }).ToList(),
            AllowedNextStatuses = GetNextStatuses(order.Status)
        };
    }

    public async Task<(bool success, string? error)> UpdateStatusAsync(int orderId, int sellerId, string newStatus)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var order = await _db.OrderTables
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null) return (false, "Không tìm thấy đơn hàng.");

        if (!order.OrderItems.Any(oi => sellerProductIds.Contains(oi.ProductId ?? 0)))
            return (false, "Bạn không có quyền cập nhật đơn hàng này.");

        var allowed = GetNextStatuses(order.Status);
        if (!allowed.Contains(newStatus))
            return (false, "Trạng thái không hợp lệ.");

        order.Status = newStatus;
        await _db.SaveChangesAsync();
        return (true, null);
    }

    /// <summary>
    /// Lấy hoặc khởi tạo phiếu vận chuyển giả lập (in lại không sinh mã vận đơn mới)
    /// </summary>
    public async Task<ShippingLabelViewModel?> GetOrCreateShippingLabelAsync(int orderId, int sellerId)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var order = await _db.OrderTables
            .Include(o => o.Buyer)
            .Include(o => o.Address)
            .Include(o => o.Payments)
            .Include(o => o.ShippingInfos)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null) return null;

        var sellerItems = order.OrderItems
            .Where(oi => sellerProductIds.Contains(oi.ProductId ?? 0))
            .ToList();
        if (!sellerItems.Any()) return null;

        var shipping = order.ShippingInfos.FirstOrDefault();
        if (shipping == null)
        {
            shipping = new ShippingInfo
            {
                OrderId = order.Id,
                Carrier = "MAVIO Express",
                TrackingNumber = $"MV{order.Id:D6}{DateTime.UtcNow:yyMMdd}",
                Status = order.Status == "Delivered" ? "Delivered" : "ReadyToShip",
                EstimatedArrival = (order.OrderDate ?? DateTime.UtcNow).AddDays(3)
            };
            _db.ShippingInfos.Add(shipping);
            await _db.SaveChangesAsync();
        }
        else if (string.IsNullOrWhiteSpace(shipping.TrackingNumber))
        {
            shipping.TrackingNumber = $"MV{order.Id:D6}{DateTime.UtcNow:yyMMdd}";
            if (string.IsNullOrWhiteSpace(shipping.Carrier))
                shipping.Carrier = "MAVIO Express";
            await _db.SaveChangesAsync();
        }

        var seller = await _db.Users
            .AsNoTracking()
            .Include(u => u.Stores)
            .Include(u => u.Addresses)
            .FirstOrDefaultAsync(u => u.Id == sellerId);

        var sellerStore = seller?.Stores.FirstOrDefault();
        var sellerAddr = seller?.Addresses.FirstOrDefault(a => a.IsDefault == true) ?? seller?.Addresses.FirstOrDefault();
        var buyerAddr = order.Address;
        var payment = order.Payments.FirstOrDefault();

        return new ShippingLabelViewModel
        {
            OrderId = order.Id,
            TrackingNumber = shipping.TrackingNumber!,
            Carrier = shipping.Carrier ?? "MAVIO Express",
            ShippingStatus = shipping.Status ?? "ReadyToShip",
            EstimatedArrival = shipping.EstimatedArrival,
            OrderDate = order.OrderDate,
            StoreName = sellerStore?.StoreName ?? seller?.Username ?? "SellerHub Store",
            SellerAddress = sellerAddr != null
                ? $"{sellerAddr.Street}, {sellerAddr.City}, {sellerAddr.Country}"
                : "Kho hàng SellerHub",
            BuyerName = buyerAddr?.FullName ?? order.Buyer?.Username ?? "Khách hàng",
            BuyerPhone = buyerAddr?.Phone ?? "—",
            ShippingAddress = buyerAddr != null
                ? $"{buyerAddr.Street}, {buyerAddr.City}, {buyerAddr.Country}"
                : "Chưa có địa chỉ giao hàng",
            TotalPrice = order.TotalPrice ?? sellerItems.Sum(i => (i.Quantity ?? 0) * (i.UnitPrice ?? 0m)),
            PaymentMethod = payment?.Method ?? "COD",
            Items = sellerItems.Select(oi => new OrderProductItem
            {
                ProductTitle = oi.Product?.Title ?? "Sản phẩm",
                ImageUrl = GetFirstImage(oi.Product?.Images),
                Quantity = oi.Quantity ?? 0,
                UnitPrice = oi.UnitPrice ?? 0
            }).ToList()
        };
    }

    private static List<string> GetNextStatuses(string? current) => current switch
    {
        "Pending" => new() { "Confirmed", "Failed" },
        "Confirmed" => new() { "Shipping" },
        "Shipping" => new() { "Delivered", "Failed" },
        _ => new()
    };

    private static string? GetFirstImage(string? images) =>
        string.IsNullOrEmpty(images) ? null : images.Split(';').FirstOrDefault();
}
