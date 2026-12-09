using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
public class ReviewController : Controller
{
    private readonly IReviewService _reviewService;
    private readonly ILogger<ReviewController> _logger;

    public ReviewController(IReviewService reviewService, ILogger<ReviewController> logger)
    {
        _reviewService = reviewService;
        _logger = logger;
    }

    private int GetCurrentSellerId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : 0;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? rating, string? status, string? search, int page = 1)
    {
        var sellerId = GetCurrentSellerId();
        var vm = await _reviewService.GetReviewsAsync(sellerId, rating, status, search, page, 10);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int reviewId, string replyContent, int? rating, string? status, string? search, int page = 1)
    {
        var sellerId = GetCurrentSellerId();
        var (success, message) = await _reviewService.ReplyAsync(reviewId, sellerId, replyContent);

        if (success)
        {
            _logger.LogInformation("Seller {SellerId} đã trả lời đánh giá {ReviewId}.", sellerId, reviewId);
            TempData["SuccessMessage"] = message;
        }
        else
        {
            TempData["ErrorMessage"] = message;
        }

        return RedirectToAction(nameof(Index), new { rating, status, search, page });
    }

    [HttpGet]
    public async Task<IActionResult> SystemFeedback()
    {
        var sellerId = GetCurrentSellerId();
        var vm = new SystemFeedbackPageVm
        {
            History = await _reviewService.GetSystemFeedbacksAsync(sellerId)
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SystemFeedback(SystemFeedbackPageVm model)
    {
        var sellerId = GetCurrentSellerId();
        if (!ModelState.IsValid)
        {
            model.History = await _reviewService.GetSystemFeedbacksAsync(sellerId);
            return View(model);
        }

        var (success, message) = await _reviewService.CreateSystemFeedbackAsync(sellerId, model.Title, model.Category, model.Content);
        if (success)
        {
            _logger.LogInformation("Seller {SellerId} đã gửi phản hồi hệ thống.", sellerId);
            TempData["SuccessMessage"] = message;
            return RedirectToAction(nameof(SystemFeedback));
        }

        TempData["ErrorMessage"] = message;
        model.History = await _reviewService.GetSystemFeedbacksAsync(sellerId);
        return View(model);
    }
}
