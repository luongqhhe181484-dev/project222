using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SellerPlatform.Services;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Controllers;

// Toàn bộ controller: Seller + VerifiedSeller + Admin đều vào được (xem danh sách)
// Riêng Create POST được restrict xuống chỉ VerifiedSeller theo eBay requirement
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

    // ── Danh sách sản phẩm ─────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? search = null, string? status = null)
    {
        var sellerId = GetSellerId();
        var vm = await _productService.GetListAsync(sellerId, page, search, status);
        return View(vm);
    }

    // ── Đăng sản phẩm mới ─────────────────────────────────────────────────
    // eBay rule: chỉ VerifiedSeller mới được đăng sản phẩm
    [HttpGet]
    [Authorize(Roles = "VerifiedSeller,Admin")]
    public async Task<IActionResult> Create()
    {
        var vm = await _productService.GetCreateFormAsync();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("create-product")]
    [Authorize(Roles = "VerifiedSeller,Admin")]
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

        TempData["Success"] = $"Đã đăng sản phẩm \"{vm.Title}\" thành công!";
        return RedirectToAction(nameof(Index));
    }

    // ── Sửa sản phẩm ──────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var sellerId = GetSellerId();
        var vm = await _productService.GetForEditAsync(id, sellerId);
        if (vm == null)
        {
            TempData["Error"] = "Không tìm thấy sản phẩm hoặc bạn không có quyền sửa.";
            return RedirectToAction(nameof(Index));
        }
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductEditViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            var form = await _productService.GetForEditAsync(id, GetSellerId());
            if (form != null)
            {
                vm.ExistingImageUrls = form.ExistingImageUrls;
                vm.Categories = form.Categories;
            }
            return View(vm);
        }

        var sellerId = GetSellerId();
        var (success, error) = await _productService.UpdateAsync(id, sellerId, vm);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error!);
            var form = await _productService.GetForEditAsync(id, sellerId);
            if (form != null)
            {
                vm.ExistingImageUrls = form.ExistingImageUrls;
                vm.Categories = form.Categories;
            }
            return View(vm);
        }

        TempData["Success"] = "Đã cập nhật sản phẩm thành công.";
        return RedirectToAction(nameof(Index));
    }

    // ── Tạm ẩn / Hiện lại ─────────────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleHide(int id)
    {
        var sellerId = GetSellerId();
        var (success, error, isNowHidden) = await _productService.ToggleHideAsync(id, sellerId);

        if (!success)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] = isNowHidden
                ? "Sản phẩm đã được tạm ẩn."
                : "Sản phẩm đã được hiển thị trở lại.";
        }

        return RedirectToAction(nameof(Index));
    }

    // ── Gỡ sản phẩm ───────────────────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var sellerId = GetSellerId();
        var (success, error) = await _productService.DeleteAsync(id, sellerId);

        TempData[success ? "Success" : "Error"] = success
            ? "Đã gỡ sản phẩm thành công."
            : error;

        return RedirectToAction(nameof(Index));
    }

    // ── NV5: Relist — đăng lại tin đã kết thúc ────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "VerifiedSeller,Admin")]
    public async Task<IActionResult> Relist(int id)
    {
        var sellerId = GetSellerId();
        var (success, error, newId) = await _productService.RelistAsync(id, sellerId);

        if (!success)
        {
            TempData["Error"] = error;
            return RedirectToAction(nameof(Index), new { status = "ended" });
        }

        TempData["Success"] = "Đã đăng lại sản phẩm thành công!";
        return RedirectToAction(nameof(Edit), new { id = newId });
    }

    private int GetSellerId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
