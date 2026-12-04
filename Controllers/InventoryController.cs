using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
public class InventoryController : Controller
{
    private readonly InventoryService _inventoryService;

    public InventoryController(InventoryService inventoryService) => _inventoryService = inventoryService;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? search = null, string? stock = null)
    {
        var sellerId = GetSellerId();
        var vm = await _inventoryService.GetListAsync(sellerId, page, search, stock);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var sellerId = GetSellerId();
        var vm = await _inventoryService.GetUpdateAsync(id, sellerId);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(InventoryUpdateViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var sellerId = GetSellerId();
        var success = await _inventoryService.UpdateQuantityAsync(vm.InventoryId, sellerId, vm.Quantity);

        TempData[success ? "Success" : "Error"] = success
            ? $"Đã cập nhật tồn kho sản phẩm \"{vm.ProductTitle}\"."
            : "Không thể cập nhật tồn kho.";

        return RedirectToAction(nameof(Index));
    }

    private int GetSellerId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
