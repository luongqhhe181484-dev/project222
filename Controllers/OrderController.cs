using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
public class OrderController : Controller
{
    private readonly OrderService _orderService;

    public OrderController(OrderService orderService) => _orderService = orderService;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null, string? search = null)
    {
        var sellerId = GetSellerId();
        var vm = await _orderService.GetListAsync(sellerId, page, status, search);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Detail(int id)
    {
        var sellerId = GetSellerId();
        var vm = await _orderService.GetDetailAsync(id, sellerId);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string newStatus)
    {
        var sellerId = GetSellerId();
        var (success, error) = await _orderService.UpdateStatusAsync(id, sellerId, newStatus);

        if (success)
            TempData["Success"] = "Cập nhật trạng thái đơn hàng thành công.";
        else
            TempData["Error"] = error ?? "Không thể cập nhật trạng thái.";

        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> ShippingLabel(int id)
    {
        var sellerId = GetSellerId();
        var vm = await _orderService.GetOrCreateShippingLabelAsync(id, sellerId);
        if (vm == null) return NotFound();
        return View(vm);
    }

    private int GetSellerId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
