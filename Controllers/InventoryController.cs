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
        var (success, error, currentQuantity, currentTicks) = await _inventoryService.UpdateQuantityAsync(
            vm.InventoryId, sellerId, vm.Quantity, vm.OriginalQuantity, vm.LastUpdatedTicks);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Không thể cập nhật tồn kho.");
            ModelState.Remove(nameof(vm.Quantity));
            ModelState.Remove(nameof(vm.OriginalQuantity));
            ModelState.Remove(nameof(vm.LastUpdatedTicks));
            vm.OriginalQuantity = currentQuantity;
            vm.Quantity = currentQuantity;
            vm.LastUpdatedTicks = currentTicks;
            return View(vm);
        }

        TempData["Success"] = $"Đã cập nhật tồn kho sản phẩm \"{vm.ProductTitle}\".";
        return RedirectToAction(nameof(Index));
    }

    private int GetSellerId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
