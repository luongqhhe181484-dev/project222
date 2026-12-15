using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Models;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

public class AccountController : Controller
{
    private readonly AuthService _authService;

    public AccountController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToMarketplaceOrUrl(returnUrl);
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (user, storeName) = await _authService.AuthenticateAsync(model.Identifier, model.Password);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản hoặc mật khẩu không chính xác.");
            return View(model);
        }

        await SignInUserCookieAsync(user, storeName);
        return RedirectToMarketplaceOrUrl(model.ReturnUrl);
    }

    /// <summary>
    /// Nút "Chuyển đổi Bán hàng":
    /// - Đã có Shop / VerifiedSeller -> Vào thẳng Dashboard Seller Center
    /// - Chưa có Shop -> Mở màn hình Đăng ký Kênh Người Bán với thông tin User ban đầu điền sẵn
    /// </summary>
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> SwitchToSeller()
    {
        var userId = GetCurrentUserId();
        var (user, store) = await _authService.GetUserWithStoreAsync(userId);
        if (user == null)
        {
            return RedirectToAction(nameof(Login));
        }

        var isSeller = string.Equals(user.Role, "VerifiedSeller", StringComparison.OrdinalIgnoreCase)
                       || string.Equals(user.Role, "Seller", StringComparison.OrdinalIgnoreCase)
                       || store != null;

        if (isSeller)
        {
            await SignInUserCookieAsync(user, store?.StoreName);
            return RedirectToAction("Index", "Dashboard");
        }

        return View("RegisterSeller", BuildRegisterSellerViewModel(user, store));
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> RegisterSeller()
    {
        var userId = GetCurrentUserId();
        var (user, store) = await _authService.GetUserWithStoreAsync(userId);
        if (user == null)
        {
            return RedirectToAction(nameof(Login));
        }

        if (store != null && string.Equals(user.Role, "VerifiedSeller", StringComparison.OrdinalIgnoreCase))
        {
            await SignInUserCookieAsync(user, store.StoreName);
            return RedirectToAction("Index", "Dashboard");
        }

        return View(BuildRegisterSellerViewModel(user, store));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterSeller(RegisterSellerViewModel model)
    {
        // Luôn lấy UserId từ Cookie xác thực đã mã hóa trên Server (không nhận UserId từ form để chống giả mạo IDOR)
        var userId = GetCurrentUserId();
        var (currentUser, _) = await _authService.GetUserWithStoreAsync(userId);
        if (currentUser == null)
        {
            return RedirectToAction(nameof(Login));
        }

        // Gán lại thông tin tài khoản gốc từ DB để hiển thị đúng nếu có lỗi Validation
        model.AccountUsername = currentUser.Username;
        model.AccountEmail = currentUser.Email;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (success, errorMessage, updatedUser, store) = await _authService.ActivateSellerModeAsync(userId, model);
        if (!success || updatedUser == null)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Không thể kích hoạt tài khoản bán hàng.");
            return View(model);
        }

        // Làm mới Cookie với Role = VerifiedSeller và tên Gian hàng mới
        await SignInUserCookieAsync(updatedUser, store?.StoreName);
        TempData["Success"] = $"Chúc mừng! Gian hàng \"{store?.StoreName}\" đã được kích hoạt và liên kết với tài khoản {updatedUser.Email}.";
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        if (User.IsInRole("Seller"))
        {
            TempData["Error"] = "Tài khoản Người bán của bạn chưa được xác minh (VerifiedSeller) nên chưa thể đăng sản phẩm mới.";
            return RedirectToAction("Index", "Product");
        }

        TempData["Error"] = "Bạn cần kích hoạt chế độ Người bán để truy cập chức năng này.";
        return RedirectToAction(nameof(RegisterSeller));
    }

    private static RegisterSellerViewModel BuildRegisterSellerViewModel(User user, Store? store)
    {
        var defaultAddress = user.Addresses.FirstOrDefault(a => a.IsDefault == true)
                             ?? user.Addresses.FirstOrDefault();

        return new RegisterSellerViewModel
        {
            AccountUsername = user.Username,
            AccountEmail = user.Email,
            StoreName = store?.StoreName ?? $"{user.Username} Shop",
            FullName = string.Empty,
            Phone = defaultAddress?.Phone ?? string.Empty,
            Street = defaultAddress?.Street ?? string.Empty,
            City = defaultAddress?.City ?? string.Empty,
            Description = store?.Description
        };
    }

    private async Task SignInUserCookieAsync(User user, string? storeName)
    {
        var displayName = !string.IsNullOrWhiteSpace(storeName)
            ? storeName
            : (!string.IsNullOrWhiteSpace(user.Username) ? user.Username : user.Email ?? "Người dùng");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, displayName),
            new(ClaimTypes.Role, user.Role ?? "Buyer")
        };

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims.Add(new Claim(ClaimTypes.Email, user.Email));
        }

        if (!string.IsNullOrWhiteSpace(user.Username))
        {
            claims.Add(new Claim("Username", user.Username));
        }

        if (!string.IsNullOrWhiteSpace(user.AvatarUrl))
        {
            claims.Add(new Claim("AvatarUrl", user.AvatarUrl));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });
    }

    private IActionResult RedirectToMarketplaceOrUrl(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) &&
            Url.IsLocalUrl(returnUrl) &&
            !returnUrl.StartsWith("/Account/Login", StringComparison.OrdinalIgnoreCase))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    private int GetCurrentUserId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    }
}
