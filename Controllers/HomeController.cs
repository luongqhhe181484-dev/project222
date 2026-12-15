using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;

namespace SellerPlatform.Controllers;

[AllowAnonymous]
public class HomeController : Controller
{
    private readonly CloneEbayDbContext _db;

    public HomeController(CloneEbayDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Trang chủ mua sắm MAVIO: khách vãng lai xem được ngay, sau khi đăng nhập hiện nút Seller Hub / Gian bán hàng
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(string? q = null, int? categoryId = null)
    {
        var query = _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.Title == null || !p.Title.StartsWith("[ẨN] "))
            .AsQueryable();

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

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
        ViewBag.SelectedCategoryId = categoryId;
        ViewBag.Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        return View(products);
    }
}
