using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class ReportService
{
    private readonly CloneEbayDbContext _db;

    public ReportService(CloneEbayDbContext db) => _db = db;

    public async Task<ReportViewModel> GetReportAsync(int sellerId, int year)
    {
        var sellerOrders = OrderService.SellerOrders(_db, sellerId);
        var deliveredIds = sellerOrders.Where(o => o.Status == FulfillmentStatus.Delivered).Select(o => o.OrderId);

        var deliveredOrders = await _db.OrderItems
            .Include(oi => oi.Order)
            .Include(oi => oi.Product)
            .Where(oi => oi.Product != null && oi.Product.SellerId == sellerId
                && oi.Order != null
                && oi.OrderId.HasValue && deliveredIds.Contains(oi.OrderId.Value)
                && oi.Order.OrderDate.HasValue
                && oi.Order.OrderDate.Value.Year == year)
            .ToListAsync();

        var statusSummary = await sellerOrders.GroupBy(o => o.Status)
            .Select(g => new OrderStatusSummary { Status = g.Key, Count = g.Count() })
            .OrderByDescending(s => s.Count)
            .ToListAsync();

        var monthlyRevenue = Enumerable.Range(1, 12).Select(m =>
        {
            var monthItems = deliveredOrders.Where(oi => oi.Order!.OrderDate!.Value.Month == m).ToList();
            var revenue = monthItems.Sum(oi => (oi.UnitPrice ?? 0) * (oi.Quantity ?? 0));
            var orderCount = monthItems.Select(oi => oi.OrderId).Distinct().Count();
            return new MonthlyRevenueViewModel
            {
                MonthLabel = $"T{m}/{year}",
                Revenue = revenue,
                Orders = orderCount
            };
        }).ToList();

        var topProducts = deliveredOrders
            .GroupBy(oi => oi.ProductId)
            .Select(g => new TopProductViewModel
            {
                Title = g.First().Product?.Title ?? "Sản phẩm",
                ImageUrl = GetFirstImage(g.First().Product?.Images),
                QuantitySold = g.Sum(oi => oi.Quantity ?? 0),
                Revenue = g.Sum(oi => (oi.UnitPrice ?? 0) * (oi.Quantity ?? 0))
            })
            .OrderByDescending(p => p.QuantitySold)
            .Take(5)
            .ToList();

        var totalRevenue = deliveredOrders.Sum(oi => (oi.UnitPrice ?? 0) * (oi.Quantity ?? 0));
        var totalOrders = deliveredOrders.Select(oi => oi.OrderId).Distinct().Count();
        var totalProductsSold = deliveredOrders.Sum(oi => oi.Quantity ?? 0);

        return new ReportViewModel
        {
            Year = year,
            Month = DateTime.Now.Month,
            TotalRevenue = totalRevenue,
            TotalOrders = totalOrders,
            TotalProductsSold = totalProductsSold,
            AverageOrderValue = totalOrders > 0 ? (double)(totalRevenue / totalOrders) : 0,
            MonthlyRevenue = monthlyRevenue,
            TopProducts = topProducts,
            StatusSummary = statusSummary
        };
    }

    private static string? GetFirstImage(string? images) =>
        string.IsNullOrEmpty(images) ? null : images.Split(';').FirstOrDefault();
}
