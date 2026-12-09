using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    private int GetCurrentSellerId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : 0;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var sellerId = GetCurrentSellerId();
        var vm = await _dashboardService.GetDashboardAsync(sellerId);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Reports(string period = "month", int? year = null)
    {
        var sellerId = GetCurrentSellerId();
        var vm = await _dashboardService.GetSalesReportAsync(sellerId, period, year);
        return View(vm);
    }
}
