using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
public class ReviewController : Controller
{
    private readonly ReviewService _reviewService;

    public ReviewController(ReviewService reviewService) => _reviewService = reviewService;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, int? rating = null)
    {
        var sellerId = GetSellerId();
        var vm = await _reviewService.GetListAsync(sellerId, page, rating);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(ReviewReplyViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Phản hồi không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }

        var sellerId = GetSellerId();
        var (success, error) = await _reviewService.ReplyAsync(sellerId, vm.ReviewId, vm.Reply);

        TempData[success ? "Success" : "Error"] = success
            ? "Đã gửi phản hồi thành công."
            : error ?? "Không thể gửi phản hồi.";

        return RedirectToAction(nameof(Index));
    }

    private int GetSellerId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
