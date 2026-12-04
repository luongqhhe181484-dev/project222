using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller")]
public class InventoryController(Tv3Service service) : Controller
{
    private bool Seller(out int seller) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out seller);

    [HttpGet]
    public async Task<IActionResult> Index() =>
        Seller(out var seller) ? View(await service.Stock(seller)) : Forbid();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int product, int? expected, int? quantity)
    {
        if (!Seller(out var seller)) return Forbid();
        if (!ModelState.IsValid || expected is null || quantity is null or < 0)
        {
            TempData["Error"] = "Nhập số lượng nguyên từ 0 trở lên.";
            return RedirectToAction(nameof(Index));
        }
        var result = await service.SetStock(seller, product, expected.Value, quantity.Value);
        if (result == "NOT_OWNED") return NotFound();
        if (result == "OK") TempData["Success"] = "Đã lưu số lượng tồn.";
        else TempData["Error"] = "Tồn kho đã thay đổi. Kiểm tra số mới trước khi lưu lại.";
        return RedirectToAction(nameof(Index));
    }
}
