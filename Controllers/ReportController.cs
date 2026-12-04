using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
public class ReportController : Controller
{
    private readonly ReportService _reportService;

    public ReportController(ReportService reportService) => _reportService = reportService;

    [HttpGet]
    public async Task<IActionResult> Index(int? year = null)
    {
        var sellerId = GetSellerId();
        var selectedYear = year ?? DateTime.Now.Year;
        var vm = await _reportService.GetReportAsync(sellerId, selectedYear);
        return View(vm);
    }

    private int GetSellerId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
