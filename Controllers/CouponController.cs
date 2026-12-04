using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller")]
public class CouponController(Tv3Service service) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var seller)) return Forbid();
        ViewBag.Products = await service.Products(seller).ToListAsync();
        return View(await service.Coupons(seller));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int product, string? code, decimal? percent,
        DateTime? start, DateTime? end, int? limit)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var seller)) return Forbid();
        code = code?.Trim().ToUpperInvariant();
        if (!ModelState.IsValid || !Regex.IsMatch(code ?? "", @"\A[A-Z0-9_-]{1,50}\z")
            || percent is null or < 1 or > 100 || decimal.Round(percent.Value, 2) != percent
            || limit is null or < 1 || start is null || end is null || start >= end
            || start.Value.Year < 1754 || end.Value.Year > 9998)
        {
            TempData["Error"] = "Kiểm tra mã, mức giảm (1–100%, tối đa 2 số lẻ), thời hạn và số lượt.";
            return RedirectToAction(nameof(Index));
        }
        // Giá trị datetime-local nhập theo giờ Việt Nam, lưu UTC nhất quán với SQL.
        var result = await service.CreateCoupon(seller, new Coupon {
            ProductId = product, Code = code, DiscountPercent = percent, MaxUsage = limit,
            StartDate = start.Value.AddHours(-7), EndDate = end.Value.AddHours(-7)
        });
        if (result == "NOT_OWNED") return NotFound();
        if (result == "OK") TempData["Success"] = "Đã tạo voucher.";
        else TempData["Error"] = "Sản phẩm đã có mã này.";
        return RedirectToAction(nameof(Index));
    }
}
