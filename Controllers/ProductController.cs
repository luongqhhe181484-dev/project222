using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SellerPlatform.Services;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
public class ProductController : Controller
{
    private readonly ProductService _productService;
    private readonly ILogger<ProductController> _logger;

    public ProductController(ProductService productService, ILogger<ProductController> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? search = null, int? categoryId = null, string? status = null)
    {
        var sellerId = GetSellerId();
        var vm = await _productService.GetListAsync(sellerId, page, search, categoryId, status);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = await _productService.GetCreateFormAsync();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("create-product")]
    public async Task<IActionResult> Create(ProductCreateViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            var form = await _productService.GetCreateFormAsync();
            vm.Categories = form.Categories;
            return View(vm);
        }

        var sellerId = GetSellerId();
        var (success, error) = await _productService.CreateAsync(sellerId, vm);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error!);
            var form = await _productService.GetCreateFormAsync();
            vm.Categories = form.Categories;
            return View(vm);
        }

        _logger.LogInformation("Seller {SellerId} đã đăng sản phẩm mới: {Title}", sellerId, vm.Title);
        TempData["Success"] = $"Đã thêm sản phẩm \"{vm.Title}\" thành công!";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var sellerId = GetSellerId();
        var vm = await _productService.GetEditAsync(id, sellerId);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProductEditViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            var form = await _productService.GetCreateFormAsync();
            vm.Categories = form.Categories;
            return View(vm);
        }

        var sellerId = GetSellerId();
        var (success, error) = await _productService.UpdateAsync(sellerId, vm);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error!);
            var form = await _productService.GetCreateFormAsync();
            vm.Categories = form.Categories;
            return View(vm);
        }

        TempData["Success"] = "Cập nhật sản phẩm thành công!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleHide(int id)
    {
        var sellerId = GetSellerId();
        await _productService.ToggleHideAsync(id, sellerId);
        TempData["Success"] = "Đã cập nhật trạng thái hiển thị sản phẩm.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var sellerId = GetSellerId();
        var success = await _productService.DeleteAsync(id, sellerId);
        TempData[success ? "Success" : "Error"] = success
            ? "Đã xóa sản phẩm thành công."
            : "Không thể xóa sản phẩm này.";
        return RedirectToAction(nameof(Index));
    }

    private int GetSellerId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
