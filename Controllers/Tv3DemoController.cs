using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller")]
public class Tv3DemoController(LocalShop local, Tv3Service service) : Controller
{
    private bool Enabled => local.Available(HttpContext);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!Enabled) return NotFound();
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var seller)) return Forbid();
        return View(await service.Stock(seller));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Buy(Guid request, int product, int quantity, string? code)
    {
        if (!Enabled) return NotFound();
        if (!ModelState.IsValid || request == Guid.Empty || quantity <= 0) return BadRequest();
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var seller)
            || !await service.Products(seller).AnyAsync(p => p.Id == product)) return NotFound();
        var outcome = await service.Purchase(request, product, quantity, code);
        if (Request.Headers.Accept.ToString() == "application/json")
            return StatusCode(outcome.Result == "OK" ? 200 : 409, outcome);
        if (outcome.Result == "OK") TempData["Success"] = $"Mua thử thành công. Giảm {outcome.DiscountPercent:0.##}%.";
        else TempData["Error"] = outcome.Result switch {
            "EXHAUSTED" => "Voucher đã hết lượt.", "EXPIRED" => "Voucher đã hết hạn.",
            "NOT_STARTED" => "Voucher chưa đến ngày sử dụng.", "OUT_OF_STOCK" => "Không đủ tồn kho.",
            "WRONG_PRODUCT_OR_CODE" => "Mã không áp dụng cho sản phẩm này.",
            _ => "Yêu cầu hoặc voucher không hợp lệ."
        };
        return RedirectToAction(nameof(Index));
    }
}
