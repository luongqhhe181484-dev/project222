using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

[Authorize]
public class EscrowController : Controller
{
    private readonly EscrowService _escrow;

    public EscrowController(EscrowService escrow) => _escrow = escrow;

    public async Task<IActionResult> Balance()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var sellerId))
            return RedirectToAction("Login", "Account");

        var vm = await _escrow.GetBalanceAsync(sellerId);
        return View(vm);
    }
}
