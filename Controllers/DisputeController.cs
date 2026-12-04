using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
public class DisputeController : Controller
{
    private readonly DisputeService _disputeService;

    public DisputeController(DisputeService disputeService) => _disputeService = disputeService;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null)
    {
        var sellerId = GetSellerId();
        var vm = await _disputeService.GetListAsync(sellerId, page, status);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Detail(int id)
    {
        var sellerId = GetSellerId();
        var vm = await _disputeService.GetDetailAsync(id, sellerId);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Respond(int id, string response, string newStatus)
    {
        if (string.IsNullOrWhiteSpace(response))
        {
            TempData["Error"] = "Vui lòng nhập nội dung phản hồi.";
            return RedirectToAction(nameof(Detail), new { id });
        }

        var sellerId = GetSellerId();
        var (success, error) = await _disputeService.RespondAsync(id, sellerId, response, newStatus);

        TempData[success ? "Success" : "Error"] = success
            ? "Đã gửi phản hồi khiếu nại."
            : error ?? "Không thể gửi phản hồi.";

        return RedirectToAction(nameof(Detail), new { id });
    }

    private int GetSellerId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
