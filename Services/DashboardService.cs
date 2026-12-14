using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class DashboardService : IDashboardService
{
    private readonly CloneEbayDbContext _db;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _config;

    public DashboardService(CloneEbayDbContext db, IMemoryCache cache, IConfiguration config)
    {
        _db = db;
        _cache = cache;
        _config = config;
    }

    public void InvalidateSellerCache(int sellerId)
    {
        _cache.Remove($"dashboard_stats_{sellerId}");
    }

    public async Task<DashboardIndexVm> GetDashboardAsync(int sellerId)
    {
        var sellerOrders = OrderService.SellerOrders(_db, sellerId);
        var cacheKey = $"dashboard_stats_{sellerId}";
        if (!_cache.TryGetValue(cacheKey, out DashboardStatsVm? stats) || stats == null)
        {
            var now = DateTime.UtcNow;
            var monthStart = new DateTime(now.Year, now.Month, 1);

            var currentMonthRevenue = await DeliveredItems(sellerId)
                .Where(oi => oi.Order!.OrderDate >= monthStart)
                .SumAsync(oi => (decimal?)(oi.Quantity ?? 0) * (oi.UnitPrice ?? 0m)) ?? 0m;
            var orderStatuses = await sellerOrders.Select(o => o.Status).ToListAsync();

            var totalProducts = await _db.Products
                .AsNoTracking()
                .CountAsync(p => p.SellerId == sellerId);

            var lowStockProducts = await _db.Inventories
                .AsNoTracking()
                .CountAsync(i => i.Product != null && i.Product.SellerId == sellerId && (i.Quantity ?? 0) <= 5);

            var reviews = await _db.Reviews
                .AsNoTracking()
                .Where(r => r.Product != null && r.Product.SellerId == sellerId)
                .Select(r => r.Rating ?? 0)
                .ToListAsync();

            var openDisputes = await _db.Disputes
                .AsNoTracking()
                .CountAsync(d => d.Status != "Resolved"
                    && d.Order != null
                    && _db.OrderItems.Any(oi => oi.OrderId == d.OrderId && oi.Product != null && oi.Product.SellerId == sellerId));

            stats = new DashboardStatsVm
            {
                CurrentMonthRevenue = currentMonthRevenue,
                TotalOrders = orderStatuses.Count,
                DeliveredOrders = orderStatuses.Count(s => s == "Delivered"),
                PendingOrders = orderStatuses.Count(s => FulfillmentStatus.Next(s, false).Length > 0),
                TotalProducts = totalProducts,
                LowStockProducts = lowStockProducts,
                TotalReviews = reviews.Count,
                AverageRating = reviews.Count > 0 ? Math.Round((decimal)reviews.Average(), 2) : 0m,
                OpenDisputes = openDisputes
            };

            var slidingSeconds = _config.GetValue<int?>("DashboardCache:SlidingExpirationSeconds") ?? 60;
            _cache.Set(cacheKey, stats, new MemoryCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromSeconds(slidingSeconds)
            });
        }

        var recentOrders = await sellerOrders.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.OrderId)
            .Take(8)
            .Select(o => new RecentOrderVm
            {
                OrderId = o.OrderId, OrderDate = o.OrderDate,
                Status = o.Status, SellerAmount = o.TotalPrice ?? 0
            }).ToListAsync();

        return new DashboardIndexVm
        {
            Stats = stats,
            RecentOrders = recentOrders
        };
    }

    private IQueryable<OrderItem> DeliveredItems(int sellerId)
    {
        var delivered = OrderService.SellerOrders(_db, sellerId)
            .Where(o => o.Status == FulfillmentStatus.Delivered).Select(o => o.OrderId);
        return _db.OrderItems.AsNoTracking().Where(i => i.Product != null && i.Product.SellerId == sellerId
            && i.OrderId != null && delivered.Contains(i.OrderId.Value));
    }

    public async Task<SalesReportVm> GetSalesReportAsync(int sellerId, string period = "month", int? year = null)
    {
        var selectedYear = year ?? DateTime.UtcNow.Year;
        var normalizedPeriod = string.Equals(period, "week", StringComparison.OrdinalIgnoreCase) ? "week" : "month";

        var deliveredItems = await DeliveredItems(sellerId)
            .Where(oi => oi.Order!.OrderDate != null)
            .Select(oi => new
            {
                OrderId = oi.Order!.Id,
                OrderDate = oi.Order.OrderDate!.Value,
                ProductId = oi.ProductId ?? 0,
                ProductTitle = oi.Product!.Title ?? "Sản phẩm",
                Quantity = oi.Quantity ?? 0,
                Amount = (oi.Quantity ?? 0) * (oi.UnitPrice ?? 0m)
            })
            .ToListAsync();

        var availableYears = deliveredItems
            .Select(x => x.OrderDate.Year)
            .Distinct()
            .OrderByDescending(y => y)
            .ToList();

        if (!availableYears.Contains(selectedYear))
            availableYears.Insert(0, selectedYear);

        var rows = new List<SalesPeriodRowVm>();

        if (normalizedPeriod == "week")
        {
            var cal = CultureInfo.InvariantCulture.Calendar;
            var now = DateTime.UtcNow.Date;
            for (int i = 7; i >= 0; i--)
            {
                var refDate = now.AddDays(-7 * i);
                var weekNum = cal.GetWeekOfYear(refDate, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
                var weekYear = refDate.Year;

                var matched = deliveredItems
                    .Where(x => x.OrderDate.Year == weekYear
                        && cal.GetWeekOfYear(x.OrderDate, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday) == weekNum)
                    .ToList();

                rows.Add(new SalesPeriodRowVm
                {
                    Label = $"Tuần {weekNum}/{weekYear}",
                    DeliveredOrders = matched.Select(m => m.OrderId).Distinct().Count(),
                    Revenue = matched.Sum(m => m.Amount)
                });
            }
        }
        else
        {
            for (int m = 1; m <= 12; m++)
            {
                var matched = deliveredItems
                    .Where(x => x.OrderDate.Year == selectedYear && x.OrderDate.Month == m)
                    .ToList();

                rows.Add(new SalesPeriodRowVm
                {
                    Label = $"Tháng {m:00}/{selectedYear}",
                    DeliveredOrders = matched.Select(x => x.OrderId).Distinct().Count(),
                    Revenue = matched.Sum(x => x.Amount)
                });
            }
        }

        var yearItems = normalizedPeriod == "month"
            ? deliveredItems.Where(x => x.OrderDate.Year == selectedYear).ToList()
            : deliveredItems;

        var topProducts = yearItems
            .GroupBy(x => new { x.ProductId, x.ProductTitle })
            .Select(g => new TopProductVm
            {
                ProductId = g.Key.ProductId,
                Title = g.Key.ProductTitle,
                QuantitySold = g.Sum(x => x.Quantity),
                Revenue = g.Sum(x => x.Amount)
            })
            .OrderByDescending(p => p.Revenue)
            .Take(5)
            .ToList();

        return new SalesReportVm
        {
            Period = normalizedPeriod,
            SelectedYear = selectedYear,
            AvailableYears = availableYears,
            TotalRevenue = rows.Sum(r => r.Revenue),
            TotalDeliveredOrders = rows.Sum(r => r.DeliveredOrders),
            Rows = rows,
            TopProducts = topProducts
        };
    }
}
