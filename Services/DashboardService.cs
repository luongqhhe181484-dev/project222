using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class DashboardService
{
    private readonly CloneEbayDbContext _db;
    private readonly IMemoryCache _cache;

    public DashboardService(CloneEbayDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<DashboardViewModel> GetDashboardAsync(int sellerId)
    {
        var cacheKey = $"dashboard_{sellerId}";
        if (_cache.TryGetValue(cacheKey, out DashboardViewModel? cached) && cached != null)
            return cached;

        var now = DateTime.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var weekAgo = now.AddDays(-6).Date;

        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var sellerOrders = await _db.OrderItems
            .Include(oi => oi.Order)
                .ThenInclude(o => o!.Buyer)
            .Where(oi => sellerProductIds.Contains(oi.ProductId ?? 0) && oi.Order != null)
            .Select(oi => oi.Order!)
            .Distinct()
            .ToListAsync();

        var monthlyOrders = sellerOrders
            .Where(o => o.OrderDate >= monthStart && o.Status == "Delivered")
            .ToList();

        decimal monthlyRevenue = 0;
        foreach (var order in monthlyOrders)
        {
            var items = await _db.OrderItems
                .Where(oi => oi.OrderId == order.Id && sellerProductIds.Contains(oi.ProductId ?? 0))
                .ToListAsync();
            monthlyRevenue += items.Sum(i => (i.UnitPrice ?? 0) * (i.Quantity ?? 0));
        }

        var activeProducts = await _db.Products
            .CountAsync(p => p.SellerId == sellerId && (p.Title == null || !p.Title.StartsWith("[ẨN] ")));

        var reviews = await _db.Reviews
            .Include(r => r.Product)
            .Where(r => r.Product != null && r.Product.SellerId == sellerId && r.Rating != null)
            .ToListAsync();

        double avgRating = reviews.Count > 0 ? reviews.Average(r => r.Rating ?? 0) : 0;

        var recentOrders = sellerOrders
            .OrderByDescending(o => o.OrderDate)
            .Take(5)
            .Select(o => new RecentOrderViewModel
            {
                OrderId = o.Id,
                BuyerName = o.Buyer?.Username ?? "Khách",
                TotalPrice = o.TotalPrice ?? 0,
                Status = o.Status ?? "Pending",
                OrderDate = o.OrderDate ?? DateTime.Now
            })
            .ToList();

        var weeklyRevenue = new List<DailyRevenueViewModel>();
        for (int i = 6; i >= 0; i--)
        {
            var day = now.AddDays(-i).Date;
            var dayOrders = sellerOrders
                .Where(o => o.OrderDate?.Date == day && o.Status == "Delivered")
                .ToList();

            decimal dayRevenue = 0;
            foreach (var o in dayOrders)
            {
                var items = await _db.OrderItems
                    .Where(oi => oi.OrderId == o.Id && sellerProductIds.Contains(oi.ProductId ?? 0))
                    .ToListAsync();
                dayRevenue += items.Sum(oi => (oi.UnitPrice ?? 0) * (oi.Quantity ?? 0));
            }

            weeklyRevenue.Add(new DailyRevenueViewModel
            {
                Date = day.ToString("dd/MM"),
                Amount = dayRevenue
            });
        }

        var pendingCount = sellerOrders.Count(o => o.Status == "Pending");

        var lowStockCount = await _db.Inventories
            .Include(i => i.Product)
            .CountAsync(i => i.Product != null && i.Product.SellerId == sellerId && i.Quantity < 5);

        var vm = new DashboardViewModel
        {
            MonthlyRevenue = monthlyRevenue,
            TotalOrders = sellerOrders.Count,
            ActiveProducts = activeProducts,
            AverageRating = Math.Round(avgRating, 1),
            RecentOrders = recentOrders,
            WeeklyRevenue = weeklyRevenue,
            PendingOrders = pendingCount,
            LowStockCount = lowStockCount
        };

        _cache.Set(cacheKey, vm, TimeSpan.FromMinutes(5));
        return vm;
    }
}
