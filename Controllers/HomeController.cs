using System.Security.Claims;
using SellerPlatform.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;

namespace SellerPlatform.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly CloneEbayDbContext _db;

    public HomeController(CloneEbayDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> OrderUpdates([FromServices] OrderService orders, int page = 1)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var buyerId)) return Forbid();
        return View(await orders.GetBuyerUpdatesAsync(buyerId, page));
    }

    /// <summary>
    /// Trang chủ mua sắm giả lập sau khi User đăng nhập (chứa nút Chuyển đổi Bán hàng)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(string? q = null)
    {
        var query = _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var keyword = q.Trim();
            query = query.Where(p => p.Title != null && p.Title.Contains(keyword));
        }

        var products = await query
            .OrderByDescending(p => p.Id)
            .Take(12)
            .ToListAsync();

        ViewBag.SearchQuery = q;
        return View(products);
    }
}
