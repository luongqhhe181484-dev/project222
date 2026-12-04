using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

public class AccountController(CloneEbayDbContext db, LocalShop local, IPasswordHasher<User> hasher,
    ILogger<AccountController> logger) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Inventory");
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string? login, string? password, string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        ViewBag.Login = login;
        if (local.Enabled && !local.Available(HttpContext)) return Forbid();
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password)) return View();
        try
        {
            if (local.Enabled) await local.PrepareAsync(hasher, logger);
            var name = login.Trim();
            var account = await db.Users.AsNoTracking().FirstOrDefaultAsync(u =>
                (u.Username == name || u.Email == name) && (u.Role == "Seller" || u.Role == "VerifiedSeller"));
            if (account?.Password != null && (account.Email != LocalShop.Email || local.Available(HttpContext))
                && ValidPassword(account, password))
            {
                var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, account.Id.ToString()),
                    new(ClaimTypes.Name, account.Username ?? name), new(ClaimTypes.Role, account.Role!) };
                var scheme = CookieAuthenticationDefaults.AuthenticationScheme;
                await HttpContext.SignInAsync(scheme, new ClaimsPrincipal(new ClaimsIdentity(claims, scheme)));
                if (Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl!);
                return RedirectToAction("Index", "Inventory");
            }
            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu seller chưa đúng.");
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException or IOException)
        {
            logger.LogError(ex, "Không thể mở dữ liệu seller");
            var detail = ex.GetBaseException();
            var reason = detail is SqlException sql ? $"SQL {sql.Number}: {sql.Message}" : detail.Message;
            ModelState.AddModelError("", local.Available(HttpContext)
                ? $"Không mở được CloneEbayDB. {reason}"
                : "Không mở được dữ liệu shop. Vui lòng liên hệ quản trị viên.");
        }
        return View();
    }

    private bool ValidPassword(User account, string password)
    {
        try { return hasher.VerifyHashedPassword(account, account.Password!, password) != PasswordVerificationResult.Failed; }
        catch (FormatException) { return false; }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied() => StatusCode(403, "Tài khoản chưa có quyền truy cập.");
}
