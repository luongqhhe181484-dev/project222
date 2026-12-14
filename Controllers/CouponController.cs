using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
public class CouponController : Controller
{
    private readonly CouponService _couponService;

    public CouponController(CouponService couponService) => _couponService = couponService;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null)
    {
        var sellerId = GetSellerId();
        var vm = await _couponService.GetListAsync(sellerId, page, status);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var sellerId = GetSellerId();
        var vm = await _couponService.GetCreateFormAsync(sellerId);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CouponCreateViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            var sellerId = GetSellerId();
            var form = await _couponService.GetCreateFormAsync(sellerId);
            vm.Products = form.Products;
            return View(vm);
        }

        var id = GetSellerId();
        var (success, error) = await _couponService.CreateAsync(id, vm);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error!);
            var form = await _couponService.GetCreateFormAsync(id);
            vm.Products = form.Products;
            return View(vm);
        }

        TempData["Success"] = $"Đã tạo voucher \"{vm.Code}\" thành công!";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Validate()
    {
        var sellerId = GetSellerId();
        var vm = await _couponService.GetValidateFormAsync(sellerId);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Validate(CouponValidateViewModel vm, string? actionType = "validate")
    {
        var sellerId = GetSellerId();
        var form = await _couponService.GetValidateFormAsync(sellerId);
        vm.Products = form.Products;

        if (!ModelState.IsValid) return View(vm);

        vm.Result = actionType == "apply"
            ? await _couponService.ApplyAsync(sellerId, vm.Code, vm.ProductId, vm.OrderAmount)
            : await _couponService.ValidateAsync(sellerId, vm.Code, vm.ProductId, vm.OrderAmount);

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Check(string code, int? productId = null, decimal? orderAmount = null)
    {
        var sellerId = GetSellerId();
        var result = await _couponService.ValidateAsync(sellerId, code, productId, orderAmount);
        return Json(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var sellerId = GetSellerId();
        var success = await _couponService.DeleteAsync(id, sellerId);
        TempData[success ? "Success" : "Error"] = success
            ? "Đã xóa voucher thành công."
            : "Không thể xóa voucher này.";
        return RedirectToAction(nameof(Index));
    }

    private int GetSellerId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
