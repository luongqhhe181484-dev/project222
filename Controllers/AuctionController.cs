using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
public class AuctionController : Controller
{
    private readonly AuctionService _service;

    public AuctionController(AuctionService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        var vm = await _service.GetSellerAuctionsAsync(GetSellerId(), page);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Detail(int id)
    {
        var vm = await _service.GetAuctionDetailAsync(id, GetSellerId());
        if (vm == null)
        {
            TempData["Error"] = "Không tìm thấy phiên đấu giá.";
            return RedirectToAction(nameof(Index));
        }
        return View(vm);
    }

    // Buyer đặt giá (có thể gọi từ buyer side hoặc demo)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceBid(int productId, decimal maxAmount)
    {
        var bidderId = GetSellerId(); // trong thực tế đây là buyerId
        var (success, error, newBid) = await _service.PlaceBidAsync(productId, bidderId, maxAmount);

        TempData[success ? "Success" : "Error"] = success
            ? $"Đặt giá thành công! Giá hiện tại: {newBid:N0} ₫"
            : error;

        return RedirectToAction(nameof(Detail), new { id = productId });
    }

    private int GetSellerId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
