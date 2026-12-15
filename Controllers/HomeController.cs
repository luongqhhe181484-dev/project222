using System.Security.Claims;
using SellerPlatform.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;

namespace SellerPlatform.Controllers;

[AllowAnonymous]
public class HomeController : Controller
{
    private readonly CloneEbayDbContext _db;

    private readonly OrderService _orders;

    public HomeController(CloneEbayDbContext db, OrderService orders)
    {
        _db = db;
        _orders = orders;
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> OrderUpdates(int page = 1)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var buyerId)) return Forbid();
        return View(await _orders.GetBuyerUpdatesAsync(buyerId, page));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReadUpdates(int id, int sellerId, int throughId, int page = 1)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var buyerId)) return Forbid();
        await _orders.MarkReadAsync(buyerId, id, sellerId, throughId);
        return RedirectToAction(nameof(OrderUpdates), new { page });
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ReturnLabel(int id, int sellerId)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var buyerId)) return Forbid();
        var label = await _orders.GetReturnLabelAsync(id, sellerId, buyerId);
        return label == null ? NotFound() : View(label);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> OrderRequest(int id, int sellerId, string? operation, string? reason)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var buyerId)) return Forbid();
        var result = await _orders.BuyerActionAsync(id, sellerId, buyerId, operation, reason);
        if (result.Outcome == OrderActionOutcome.NotFound) return NotFound();
        TempData[result.Outcome == OrderActionOutcome.Rejected ? "Error" : "Success"] = result.Message;
        return RedirectToAction(nameof(OrderUpdates));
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

        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var buyerId))
            ViewBag.UnreadUpdates = await _orders.CountUnreadAsync(buyerId);
        ViewBag.SearchQuery = q;
        ViewBag.SelectedCategoryId = categoryId;
        ViewBag.Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        return View(products);
    }
}
