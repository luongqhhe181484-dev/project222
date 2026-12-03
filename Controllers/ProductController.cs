using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SellerPlatform.Services;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Controllers;

[Authorize]
public class ProductController : Controller
{
    private readonly IProductService _productService;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ProductController> _logger;
    private const int PageSize = 20;

    public ProductController(IProductService productService, IWebHostEnvironment env, ILogger<ProductController> logger)
    {
        _productService = productService;
        _env = env;
        _logger = logger;
    }

    private int SellerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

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

    // GET /Product/Create
    [EnableRateLimiting("create-product")]
    public async Task<IActionResult> Create()
    {
        await PopulateCategoriesAsync();
        return View(new ProductViewModel());
    }

    // POST /Product/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("create-product")]
    public async Task<IActionResult> Create(ProductViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync();
            return View(vm);
        }
        await _productService.CreateAsync(vm, SellerId, _env.WebRootPath);
        TempData["Success"] = "Đăng sản phẩm thành công!";
        return RedirectToAction(nameof(Index));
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
        var ok = await _productService.UpdateAsync(vm, SellerId, _env.WebRootPath);
        if (!ok) return NotFound();
        TempData["Success"] = "Cập nhật sản phẩm thành công!";
        return RedirectToAction(nameof(Index));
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
