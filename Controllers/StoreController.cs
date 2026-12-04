using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Models;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

[Authorize(Roles = "Seller,VerifiedSeller,Admin")]
public class StoreController : Controller
{
    private readonly StoreService _storeService;

    public StoreController(StoreService storeService)
    {
        _storeService = storeService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var sellerId = GetCurrentSellerId();
        var profile = await _storeService.GetSellerProfileAsync(sellerId);
        if (profile == null)
        {
            return RedirectToAction("Login", "Account");
        }

        return View(profile);
    }

    /// <summary>
    /// Thay đổi hoặc đặt lại Banner độc lập
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateBanner(IFormFile? bannerFile, bool remove = false)
    {
        var sellerId = GetCurrentSellerId();
        if (sellerId == 0) return RedirectToAction("Login", "Account");

        var (success, errorMessage) = await _storeService.UpdateBannerAsync(sellerId, bannerFile, remove);
        if (!success)
        {
            TempData["Error"] = errorMessage;
        }
        else
        {
            TempData["Success"] = remove ? "Đã đặt lại ảnh bìa mặc định." : "Đã cập nhật ảnh bìa Gian hàng!";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Thay đổi hoặc xóa Logo / Avatar độc lập
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAvatar(IFormFile? avatarFile, bool remove = false)
    {
        var sellerId = GetCurrentSellerId();
        if (sellerId == 0) return RedirectToAction("Login", "Account");

        var (success, errorMessage, updatedUser, store) = await _storeService.UpdateAvatarAsync(sellerId, avatarFile, remove);
        if (!success || updatedUser == null)
        {
            TempData["Error"] = errorMessage;
        }
        else
        {
            await RefreshUserCookieAsync(updatedUser, store?.StoreName);
            TempData["Success"] = remove ? "Đã xóa ảnh đại diện." : "Đã cập nhật ảnh đại diện Gian hàng!";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Cập nhật độc lập Tên Shop hoặc Mô tả cửa hàng
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateInfo(
        string? storeName,
        string? description,
        bool updateName = false,
        bool updateDescription = false)
    {
        var sellerId = GetCurrentSellerId();
        if (sellerId == 0) return RedirectToAction("Login", "Account");

        var (success, errorMessage, updatedUser, updatedStore) = await _storeService.UpdateStoreInfoAsync(
            sellerId,
            storeName,
            description,
            updateName,
            updateDescription);

        if (!success || updatedUser == null)
        {
            TempData["Error"] = errorMessage ?? "Không thể cập nhật thông tin Gian hàng.";
        }
        else
        {
            await RefreshUserCookieAsync(updatedUser, updatedStore?.StoreName);
            TempData["Success"] = updateName
                ? "Đã cập nhật tên Gian hàng!"
                : "Đã cập nhật giới thiệu cửa hàng!";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> PublicStore(int id)
    {
        var profile = await _storeService.GetSellerProfileAsync(id);
        if (profile == null)
        {
            return NotFound();
        }

        return View("Index", profile);
    }

    private async Task RefreshUserCookieAsync(User user, string? storeName)
    {
        var displayName = !string.IsNullOrWhiteSpace(storeName)
            ? storeName
            : (!string.IsNullOrWhiteSpace(user.Username) ? user.Username : user.Email ?? "Seller");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, displayName),
            new(ClaimTypes.Role, user.Role ?? "VerifiedSeller")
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
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });
    }

    private int GetCurrentSellerId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    }
}
