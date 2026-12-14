using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class OrderService
{
    private const int PageSize = 10;
    private readonly CloneEbayDbContext _db;
    private readonly EscrowService _escrow;

    public OrderService(CloneEbayDbContext db, EscrowService escrow)
    {
        _db = db;
        _escrow = escrow;
    }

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

        // Nghiệp vụ escrow: giữ tiền khi Confirmed, bắt đầu đếm ngược 3 ngày khi Delivered
        if (newStatus == "Confirmed")
            await _escrow.HoldAsync(orderId);
        else if (newStatus == "Delivered")
            await _escrow.StartCountdownAsync(orderId);

        return (true, null);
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
