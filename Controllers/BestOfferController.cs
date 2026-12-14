using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
public class BestOfferController : Controller
{
    private readonly BestOfferService _service;

    public BestOfferController(BestOfferService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null)
    {
        var vm = await _service.GetListAsync(GetSellerId(), page, status);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Respond(BestOfferRespondViewModel vm)
    {
        var (success, error) = await _service.RespondAsync(
            vm.OfferId, GetSellerId(), vm.Action, vm.CounterAmount, vm.Note);

        TempData[success ? "Success" : "Error"] = success
            ? vm.Action switch
            {
                "accept"  => "Đã chấp nhận offer thành công.",
                "decline" => "Đã từ chối offer.",
                "counter" => $"Đã gửi phản hồi giá {vm.CounterAmount:N0} ₫ cho buyer.",
                _         => "Đã xử lý."
            }
            : error;

        return RedirectToAction(nameof(Index));
    }

    // Endpoint demo: giả lập buyer gửi offer (dùng để test)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SimulateBuyerOffer(int productId, decimal offerAmount, string? note)
    {
        var (success, error) = await _service.SubmitOfferAsync(productId, 999999, offerAmount, note);
        TempData[success ? "Success" : "Error"] = success
            ? $"[Demo] Offer {offerAmount:N0} ₫ đã được gửi."
            : error;

        return RedirectToAction(nameof(Index));
    }

    private int GetSellerId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
