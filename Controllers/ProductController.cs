using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SellerPlatform.Services;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller")]
public class ProductController : Controller
{
    private readonly IProductService _productService;
    private readonly IRecaptchaService _recaptcha;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ProductController> _logger;
    private const int PageSize = 20;

    public ProductController(IProductService productService, IRecaptchaService recaptcha,
        IWebHostEnvironment env, ILogger<ProductController> logger)
    {
        _productService = productService;
        _recaptcha = recaptcha;
        _env = env;
        _logger = logger;
    }

    private int SellerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
    private bool IsVerified => User.IsInRole("VerifiedSeller");

    // GET /Product
    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var total = await _productService.CountSellerProductsAsync(SellerId, search);
        var products = await _productService.GetSellerProductsAsync(SellerId, search, page, PageSize);
        ViewData["Search"] = search;
        ViewData["Page"] = page;
        ViewData["TotalPages"] = (int)Math.Ceiling(total / (double)PageSize);
        ViewData["TotalCount"] = total;
        return View(products);
    }

    // GET /Product/Create  — chỉ VerifiedSeller
    [Authorize(Roles = "VerifiedSeller")]
    [EnableRateLimiting("create-product")]
    public async Task<IActionResult> Create()
    {
        await PopulateCategoriesAsync();
        ViewData["RecaptchaSiteKey"] = _recaptcha.SiteKey;
        ViewData["RecaptchaEnabled"] = _recaptcha.IsEnabled;
        return View(new ProductViewModel());
    }

    // POST /Product/Create  — chỉ VerifiedSeller
    [Authorize(Roles = "VerifiedSeller")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("create-product")]
    public async Task<IActionResult> Create(ProductViewModel vm)
    {
        // Xác minh reCaptcha (bỏ qua nếu tính năng tắt)
        var recaptchaToken = Request.Form["recaptcha-token"].ToString();
        if (!await _recaptcha.VerifyAsync(recaptchaToken))
        {
            _logger.LogWarning("Seller {SellerId} không qua reCaptcha khi đăng sản phẩm", SellerId);
            ModelState.AddModelError("", "Xác minh reCaptcha thất bại. Vui lòng thử lại.");
            await PopulateCategoriesAsync();
            ViewData["RecaptchaSiteKey"] = _recaptcha.SiteKey;
            ViewData["RecaptchaEnabled"] = _recaptcha.IsEnabled;
            return View(vm);
        }

        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync();
            ViewData["RecaptchaSiteKey"] = _recaptcha.SiteKey;
            ViewData["RecaptchaEnabled"] = _recaptcha.IsEnabled;
            return View(vm);
        }

        try
        {
            await _productService.CreateAsync(vm, SellerId, _env.WebRootPath);
            TempData["Success"] = "Đăng sản phẩm thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Seller {SellerId} đăng sản phẩm thất bại: {Message}", SellerId, ex.Message);
            TempData["Error"] = "Đã có lỗi xảy ra khi đăng sản phẩm. Vui lòng thử lại.";
            await PopulateCategoriesAsync();
            ViewData["RecaptchaSiteKey"] = _recaptcha.SiteKey;
            ViewData["RecaptchaEnabled"] = _recaptcha.IsEnabled;
            return View(vm);
        }
    }

    // GET /Product/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var vm = await _productService.GetForEditAsync(id, SellerId);
        if (vm is null) return NotFound();
        await PopulateCategoriesAsync();
        return View(vm);
    }

    // POST /Product/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProductViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync();
            return View(vm);
        }

        try
        {
            var ok = await _productService.UpdateAsync(vm, SellerId, _env.WebRootPath);
            if (!ok) return NotFound();
            TempData["Success"] = "Cập nhật sản phẩm thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Seller {SellerId} cập nhật sản phẩm {ProductId} thất bại", SellerId, vm.Id);
            TempData["Error"] = "Đã có lỗi xảy ra khi cập nhật sản phẩm.";
            await PopulateCategoriesAsync();
            return View(vm);
        }
    }

    // POST /Product/ToggleHide/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleHide(int id)
    {
        await _productService.ToggleHideAsync(id, SellerId);
        return RedirectToAction(nameof(Index));
    }

    // POST /Product/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var ok = await _productService.DeleteAsync(id, SellerId);
        if (ok) TempData["Success"] = "Đã xóa sản phẩm.";
        else TempData["Error"] = "Không tìm thấy sản phẩm.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCategoriesAsync()
    {
        ViewData["Categories"] = await _productService.GetCategoriesAsync();
    }
}
