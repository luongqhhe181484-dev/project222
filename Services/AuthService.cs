using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;

namespace SellerPlatform.Services;

public class AuthService
{
    private readonly CloneEbayDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public AuthService(CloneEbayDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    /// <summary>
    /// Băm mật khẩu theo chuẩn PBKDF2 (HMAC-SHA512 + Salt ngẫu nhiên) của ASP.NET Core Identity
    /// </summary>
    public string HashPassword(User user, string plainPassword)
    {
        return _passwordHasher.HashPassword(user, plainPassword);
    }

    /// <summary>
    /// Xác thực đăng nhập bằng Email, Số điện thoại (bảng Address) hoặc Tên đăng nhập
    /// </summary>
    public async Task<(User? User, string? StoreName)> AuthenticateAsync(string identifier, string plainPassword)
    {
        var normalized = identifier.Trim();
        if (string.IsNullOrEmpty(normalized) || string.IsNullOrEmpty(plainPassword))
        {
            return (null, null);
        }

        var user = await _db.Users
            .Include(u => u.Addresses)
            .Include(u => u.Stores)
            .FirstOrDefaultAsync(u =>
                u.Email == normalized ||
                u.Username == normalized ||
                u.Addresses.Any(a => a.Phone == normalized));

        if (user == null || string.IsNullOrWhiteSpace(user.Password))
        {
            return (null, null);
        }

        if (!VerifyPasswordInternal(user, plainPassword, out var needsRehash))
        {
            return (null, null);
        }

        if (needsRehash)
        {
            user.Password = _passwordHasher.HashPassword(user, plainPassword);
            await _db.SaveChangesAsync();
        }

        var storeName = user.Stores.FirstOrDefault()?.StoreName;
        return (user, storeName);
    }

    public async Task<(User? User, Store? Store)> GetUserWithStoreAsync(int userId)
    {
        var user = await _db.Users
            .Include(u => u.Stores)
            .Include(u => u.Addresses)
            .FirstOrDefaultAsync(u => u.Id == userId);

        return (user, user?.Stores.FirstOrDefault());
    }

    /// <summary>
    /// Kích hoạt chế độ Người bán trong Transaction:
    /// - Xác thực lại mật khẩu hiện tại của User (bảo mật nâng quyền)
    /// - Giữ nguyên thông tin User ban đầu, nâng Role lên VerifiedSeller
    /// - Lưu đồng bộ Address và Store gắn với UserId đó
    /// </summary>
    public async Task<(bool Ok, string? ErrorMessage)> ValidateSellerActivationAsync(
        int userId,
        RegisterSellerViewModel model)
    {
        var (ok, errorMessage, _) = await ValidateSellerEligibilityInternalAsync(userId, model);
        return (ok, errorMessage);
    }

    public async Task<(bool Success, string? ErrorMessage, User? User, Store? Store)> ActivateSellerModeAsync(
        int userId,
        RegisterSellerViewModel model)
    {
        var (ok, errorMessage, user) = await ValidateSellerEligibilityInternalAsync(userId, model);
        if (!ok || user == null)
        {
            return (false, errorMessage, null, null);
        }

        var normalizedFullName = RegisterSellerViewModel.NormalizeSpaces(model.FullName);
        var normalizedHolder = RegisterSellerViewModel.NormalizeSpaces(model.BankAccountHolderName);
        var cccd = model.NationalIdNumber.Trim();
        var swift = model.BankSwiftCode.Trim().ToUpperInvariant();
        var bankAccount = model.BankAccountNumber.Trim();

        var frontImageUrl = await SaveKycImageAsync(model.IdFrontImage!, userId, "front");
        var backImageUrl = await SaveKycImageAsync(model.IdBackImage!, userId, "back");

        Store? activatedStore = null;
        var strategy = _db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                // 1. Giữ nguyên thông tin gốc (Username, Email, Password Hash), nâng Role lên VerifiedSeller
                user.Role = "VerifiedSeller";

                // 2. Lưu/cập nhật thông tin Gian hàng gắn với UserId ban đầu
                var store = user.Stores.FirstOrDefault();
                if (store == null)
                {
                    store = new Store
                    {
                        SellerId = user.Id,
                        StoreName = model.StoreName.Trim(),
                        Description = string.IsNullOrWhiteSpace(model.Description)
                            ? "Gian hàng chính thức trên SellerHub"
                            : model.Description.Trim()
                    };
                    _db.Stores.Add(store);
                }
                else
                {
                    store.StoreName = model.StoreName.Trim();
                    if (!string.IsNullOrWhiteSpace(model.Description))
                    {
                        store.Description = model.Description.Trim();
                    }
                }

                // 3. Lưu/cập nhật thông tin chủ Shop & địa chỉ lấy hàng gắn với UserId ban đầu
                var defaultAddress = user.Addresses.FirstOrDefault(a => a.IsDefault == true)
                                     ?? user.Addresses.FirstOrDefault();
                if (defaultAddress == null)
                {
                    _db.Addresses.Add(new Address
                    {
                        UserId = user.Id,
                        FullName = normalizedFullName,
                        Phone = model.Phone.Trim(),
                        Street = model.Street.Trim(),
                        City = model.City.Trim(),
                        State = model.City.Trim(),
                        Country = "Việt Nam",
                        IsDefault = true
                    });
                }
                else
                {
                    defaultAddress.FullName = normalizedFullName;
                    defaultAddress.Phone = model.Phone.Trim();
                    defaultAddress.Street = model.Street.Trim();
                    defaultAddress.City = model.City.Trim();
                    defaultAddress.State = model.City.Trim();
                    defaultAddress.Country = "Việt Nam";
                    defaultAddress.IsDefault = true;
                }

                // 4. Lưu hồ sơ xác minh CCCD & Liên kết ngân hàng (eBay eKYC + Payouts)
                var verification = await _db.SellerVerifications.FirstOrDefaultAsync(v => v.UserId == user.Id);
                if (verification == null)
                {
                    verification = new SellerVerification
                    {
                        UserId = user.Id,
                        FullNameOnId = normalizedFullName,
                        NationalIdNumber = cccd,
                        DateOfBirth = model.DateOfBirth!.Value.Date,
                        IdExpiryDate = model.IdExpiryDate!.Value.Date,
                        IdFrontImageUrl = frontImageUrl,
                        IdBackImageUrl = backImageUrl,
                        BankAccountHolderName = normalizedHolder,
                        BankAccountNumber = bankAccount,
                        BankSwiftCode = swift,
                        VerifiedAt = DateTime.UtcNow
                    };
                    _db.SellerVerifications.Add(verification);
                }
                else
                {
                    verification.FullNameOnId = normalizedFullName;
                    verification.NationalIdNumber = cccd;
                    verification.DateOfBirth = model.DateOfBirth!.Value.Date;
                    verification.IdExpiryDate = model.IdExpiryDate!.Value.Date;
                    verification.IdFrontImageUrl = frontImageUrl;
                    verification.IdBackImageUrl = backImageUrl;
                    verification.BankAccountHolderName = normalizedHolder;
                    verification.BankAccountNumber = bankAccount;
                    verification.BankSwiftCode = swift;
                    verification.VerifiedAt = DateTime.UtcNow;
                }

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();
                activatedStore = store;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });

        return (true, null, user, activatedStore);
    }

    private async Task<string> SaveKycImageAsync(IFormFile file, int userId, string side)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var kycDir = Path.Combine(_env.WebRootPath, "uploads", "kyc");
        Directory.CreateDirectory(kycDir);

        var fileName = $"kyc_{userId}_{side}_{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(kycDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/uploads/kyc/{fileName}";
    }

    private bool VerifyPasswordInternal(User user, string plainPassword, out bool needsRehash)
    {
        needsRehash = false;
        if (string.IsNullOrWhiteSpace(user.Password))
        {
            return false;
        }

        try
        {
            var result = _passwordHasher.VerifyHashedPassword(user, user.Password, plainPassword);
            needsRehash = result == PasswordVerificationResult.SuccessRehashNeeded;
            return result != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private async Task<(bool Ok, string? ErrorMessage, User? User)> ValidateSellerEligibilityInternalAsync(
        int userId,
        RegisterSellerViewModel model)
    {
        var user = await _db.Users
            .Include(u => u.Stores)
            .Include(u => u.Addresses)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null || string.IsNullOrWhiteSpace(user.Password))
        {
            return (false, "Không tìm thấy thông tin tài khoản hợp lệ.", null);
        }

        if (!VerifyPasswordInternal(user, model.CurrentPassword, out _))
        {
            return (false, "Mật khẩu xác nhận không chính xác.", null);
        }

        var normalizedFullName = RegisterSellerViewModel.NormalizeSpaces(model.FullName);
        var normalizedHolder = RegisterSellerViewModel.NormalizeSpaces(model.BankAccountHolderName);
        var cccd = model.NationalIdNumber.Trim();

        if (!string.Equals(normalizedFullName, normalizedHolder, StringComparison.Ordinal))
        {
            return (false, "Tên chủ tài khoản ngân hàng phải trùng khớp 100% với Họ và tên trên CCCD.", null);
        }

        var duplicateCccd = await _db.SellerVerifications
            .AnyAsync(v => v.NationalIdNumber == cccd && v.UserId != userId);
        if (duplicateCccd)
        {
            return (false, "Số CCCD này đã được sử dụng để đăng ký một gian hàng khác trên hệ thống.", null);
        }

        if (model.IdFrontImage == null || model.IdBackImage == null)
        {
            return (false, "Vui lòng tải lên đầy đủ ảnh CCCD mặt trước và mặt sau.", null);
        }

        return (true, null, user);
    }
}
