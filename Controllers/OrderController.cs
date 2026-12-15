using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class OrderController(OrderService orders) : Controller
{
    private int SellerId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null, string? search = null) =>
        View(await orders.GetListAsync(SellerId, page, status, search));

    [HttpGet]
    public async Task<IActionResult> Detail(int id)
    {
        var order = await orders.GetDetailAsync(id, SellerId);
        return order == null ? NotFound() : View(order);
    }

    [HttpGet]
    public async Task<IActionResult> ShippingLabel(int id)
    {
        var order = await orders.GetDetailAsync(id, SellerId);
        if (order == null) return NotFound();
        if (order.CanPrint) return View(order);
        TempData["Error"] = order.HasDeliveryAddress ? "ÄÆ¡n hÃ ng chÆ°a cÃ³ phiáº¿u váº­n chuyá»ƒn Ä‘á»ƒ in."
            : "ÄÆ¡n hÃ ng thiáº¿u Ä‘á»‹a chá»‰ nháº­n Ä‘á»ƒ in phiáº¿u.";
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string? newStatus, string? note, string? pickupCode) =>
        AfterChange(id, await orders.UpdateStatusAsync(id, SellerId, newStatus, note, pickupCode));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PrepareLabel(int id) =>
        AfterChange(id, await orders.PrepareLabelAsync(id, SellerId));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason, string? note) =>
        AfterChange(id, await orders.CancelAsync(id, SellerId, reason, note));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveCancellation(int id, bool? accept)
    {
        if (accept == null) return BadRequest();
        return AfterChange(id, await orders.ResolveCancellationAsync(id, SellerId, accept));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveReturn(int id) =>
        AfterChange(id, await orders.ApproveReturnAsync(id, SellerId));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReceiveReturn(int id) =>
        AfterChange(id, await orders.ReceiveReturnAsync(id, SellerId));

    private IActionResult AfterChange(int id, OrderActionResult result)
    {
        if (result.Outcome == OrderActionOutcome.NotFound) return NotFound();
        TempData[result.Outcome is OrderActionOutcome.Rejected or OrderActionOutcome.InvalidCode ? "Error" : "Success"] = result.Message;
        return RedirectToAction(nameof(Detail), new { id });
    }
}
