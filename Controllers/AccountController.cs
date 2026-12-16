using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Models;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

public class AccountController : Controller
{
    private const string RegisterOtpCookieName = "sh_reg_otp";
    private readonly AuthService _authService;
    private readonly IDataProtector _otpProtector;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        AuthService authService,
        IDataProtectionProvider dataProtectionProvider,
        ILogger<AccountController> logger)
    {
        _authService = authService;
        _otpProtector = dataProtectionProvider.CreateProtector("SellerPlatform.RegisterSellerOtp.v1");
        _logger = logger;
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
    public async Task<IActionResult> ValidateAndSendRegisterOtp(RegisterSellerViewModel model)
    {
        var userId = GetCurrentUserId();
        if (userId <= 0)
        {
            return Unauthorized(new { ok = false, message = "Phiên đăng nhập không hợp lệ." });
        }

        // Bước này chỉ kiểm tra thông tin form trước khi mở popup OTP
        ModelState.Remove(nameof(RegisterSellerViewModel.OtpCode));
        if (!ModelState.IsValid)
        {
            var errors = ModelState
                .Where(kv => kv.Value?.Errors.Count > 0)
                .ToDictionary(
                    kv => kv.Key,
                    kv => kv.Value!.Errors.First().ErrorMessage);

            return BadRequest(new
            {
                ok = false,
                message = "Vui lòng kiểm tra lại các thông tin bị lỗi trên biểu mẫu.",
                errors
            });
        }

        var (ok, errorMessage) = await _authService.ValidateSellerActivationAsync(userId, model);
        if (!ok)
        {
            return BadRequest(new { ok = false, message = errorMessage ?? "Thông tin xác minh không hợp lệ." });
        }

        IssueRegisterSellerOtp(userId, model.Phone);
        return Json(new
        {
            ok = true,
            message = $"Mã OTP 6 chữ số đã được gửi tới số điện thoại {model.Phone}. Vui lòng nhập mã để hoàn tất đăng ký."
        });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public IActionResult SendRegisterSellerOtp()
    {
        var userId = GetCurrentUserId();
        if (userId <= 0)
        {
            return Unauthorized(new { ok = false, message = "Phiên đăng nhập không hợp lệ." });
        }

        IssueRegisterSellerOtp(userId, User.FindFirstValue(ClaimTypes.Email));
        return Json(new
        {
            ok = true,
            message = "Đã gửi lại mã OTP mới (hiệu lực 5 phút). Vui lòng nhập mã vào ô bên dưới."
        });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterSeller(RegisterSellerViewModel model)
    {
        var isAjax = string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

        // Luôn lấy UserId từ Cookie xác thực đã mã hóa trên Server (không nhận UserId từ form để chống giả mạo IDOR)
        var userId = GetCurrentUserId();
        var (currentUser, _) = await _authService.GetUserWithStoreAsync(userId);
        if (currentUser == null)
        {
            return isAjax
                ? Unauthorized(new { ok = false, message = "Phiên đăng nhập đã hết hạn." })
                : RedirectToAction(nameof(Login));
        }

        // Gán lại thông tin tài khoản gốc từ DB để hiển thị đúng nếu có lỗi Validation
        model.AccountUsername = currentUser.Username;
        model.AccountEmail = currentUser.Email;

        if (!ModelState.IsValid)
        {
            if (isAjax)
            {
                var otpFieldErr = ModelState[nameof(model.OtpCode)]?.Errors.FirstOrDefault()?.ErrorMessage;
                return BadRequest(new
                {
                    ok = false,
                    otpError = otpFieldErr,
                    message = otpFieldErr ?? "Dữ liệu biểu mẫu không hợp lệ."
                });
            }
            return View(model);
        }

        if (!VerifyRegisterSellerOtp(userId, model.OtpCode, out var otpError))
        {
            if (isAjax)
            {
                return BadRequest(new { ok = false, otpError, message = otpError });
            }
            ModelState.AddModelError(nameof(model.OtpCode), otpError);
            return View(model);
        }

        var (success, errorMessage, updatedUser, store) = await _authService.ActivateSellerModeAsync(userId, model);
        if (!success || updatedUser == null)
        {
            if (isAjax)
            {
                return BadRequest(new { ok = false, message = errorMessage ?? "Không thể kích hoạt tài khoản bán hàng." });
            }
            ModelState.AddModelError(string.Empty, errorMessage ?? "Không thể kích hoạt tài khoản bán hàng.");
            return View(model);
        }

        Response.Cookies.Delete(RegisterOtpCookieName);

        // Làm mới Cookie với Role = VerifiedSeller và tên Gian hàng mới
        await SignInUserCookieAsync(updatedUser, store?.StoreName);
        TempData["Success"] = $"Chúc mừng! Gian hàng \"{store?.StoreName}\" đã được kích hoạt và liên kết với tài khoản {updatedUser.Email}.";

        if (isAjax)
        {
            return Json(new { ok = true, redirectUrl = Url.Action("Index", "Dashboard") });
        }
        return RedirectToAction("Index", "Dashboard");
    }

    private void IssueRegisterSellerOtp(int userId, string? targetLabel)
    {
        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);
        var payload = $"{userId}|{otp}|{expiresAt.ToUnixTimeSeconds()}";
        var protectedPayload = _otpProtector.Protect(payload);

        Response.Cookies.Append(RegisterOtpCookieName, protectedPayload, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Expires = expiresAt
        });

        _logger.LogWarning("[DEMO OTP] Seller registration OTP for UserId={UserId} ({Target}): {Otp} (valid 5m)",
            userId, targetLabel ?? "N/A", otp);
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

    private bool VerifyRegisterSellerOtp(int userId, string? otpCode, out string errorMessage)
    {
        errorMessage = string.Empty;
        if (!Request.Cookies.TryGetValue(RegisterOtpCookieName, out var protectedPayload) ||
            string.IsNullOrWhiteSpace(protectedPayload))
        {
            errorMessage = "Bạn chưa bấm \"Gửi mã OTP\" hoặc mã đã hết phiên. Vui lòng gửi lại mã OTP.";
            return false;
        }

        try
        {
            var payload = _otpProtector.Unprotect(protectedPayload);
            var parts = payload.Split('|');
            if (parts.Length != 3 ||
                !int.TryParse(parts[0], out var tokenUserId) ||
                !long.TryParse(parts[2], out var expUnix))
            {
                errorMessage = "Dữ liệu OTP không hợp lệ. Vui lòng bấm gửi lại mã mới.";
                return false;
            }

            if (tokenUserId != userId)
            {
                errorMessage = "Mã OTP không khớp với tài khoản hiện tại.";
                return false;
            }

            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > expUnix)
            {
                errorMessage = "Mã OTP đã hết hạn (quá 5 phút). Vui lòng bấm gửi lại mã mới.";
                return false;
            }

            if (!string.Equals(parts[1], otpCode?.Trim(), StringComparison.Ordinal))
            {
                errorMessage = "Mã OTP không chính xác. Vui lòng kiểm tra lại.";
                return false;
            }

            return true;
        }
        catch
        {
            errorMessage = "Không thể xác thực mã OTP. Vui lòng bấm gửi lại mã mới.";
            return false;
        }
    }

    private int GetCurrentUserId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    }
}
