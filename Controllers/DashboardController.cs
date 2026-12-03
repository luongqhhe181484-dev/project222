using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly CloneEbayDbContext _db;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _config;

    public DashboardController(CloneEbayDbContext db, IMemoryCache cache, IConfiguration config)
    {
        _db = db;
        _cache = cache;
        _config = config;
    }

    public async Task<IActionResult> Index()
    {
        var sellerIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(sellerIdStr, out var sellerId))
            return RedirectToAction("Login", "Account");

        var cacheSeconds = _config.GetValue("DashboardCache:SlidingExpirationSeconds", 60);
        var cacheKey = $"dashboard_{sellerId}";

        var vm = await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.SlidingExpiration = TimeSpan.FromSeconds(cacheSeconds);
            return await BuildDashboardAsync(sellerId);
        });

        return View(vm);
    }

    private async Task<DashboardViewModel> BuildDashboardAsync(int sellerId)
    {
        var now = DateTime.Now;
        var startOfMonth = new DateTime(now.Year, now.Month, 1);

        var revenue = await _db.OrderItems
            .Where(oi => oi.Product!.SellerId == sellerId
                      && oi.Order!.OrderDate >= startOfMonth
                      && oi.Order.Status == "Delivered")
            .SumAsync(oi => (decimal?)(oi.UnitPrice * oi.Quantity)) ?? 0;

        var orderCount = await _db.OrderItems
            .Where(oi => oi.Product!.SellerId == sellerId
                      && oi.Order!.OrderDate >= startOfMonth)
            .Select(oi => oi.OrderId)
            .Distinct()
            .CountAsync();

        var productCount = await _db.Products
            .CountAsync(p => p.SellerId == sellerId && !p.Title!.StartsWith("[ẨN] "));

        var avgRating = await _db.Reviews
            .Where(r => r.Product!.SellerId == sellerId)
            .AverageAsync(r => (double?)r.Rating) ?? 0;

        var recentOrders = await _db.OrderItems
            .Include(oi => oi.Product)
            .Include(oi => oi.Order).ThenInclude(o => o!.Buyer)
            .Where(oi => oi.Product!.SellerId == sellerId)
            .OrderByDescending(oi => oi.Order!.OrderDate)
            .Take(10)
            .Select(oi => new RecentOrderRow
            {
                OrderId = oi.OrderId ?? 0,
                ProductTitle = oi.Product!.Title,
                BuyerName = oi.Order!.Buyer!.Username ?? oi.Order.Buyer.Email,
                Quantity = oi.Quantity,
                UnitPrice = oi.UnitPrice,
                OrderDate = oi.Order.OrderDate,
                Status = oi.Order.Status
            })
            .ToListAsync();

        return new DashboardViewModel
        {
            RevenueThisMonth = revenue,
            OrderCountThisMonth = orderCount,
            ProductCount = productCount,
            AverageRating = Math.Round(avgRating, 1),
            RecentOrders = recentOrders
        };
    }
}
