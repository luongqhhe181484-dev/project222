using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;

namespace SellerPlatform.Services;

public class AuthService
{
    private readonly CloneEbayDbContext _db;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public AuthService(CloneEbayDbContext db)
    {
        _db = db;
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
    public async Task<(bool Success, string? ErrorMessage, User? User, Store? Store)> ActivateSellerModeAsync(
        int userId,
        RegisterSellerViewModel model)
    {
        var user = await _db.Users
            .Include(u => u.Stores)
            .Include(u => u.Addresses)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null || string.IsNullOrWhiteSpace(user.Password))
        {
            return (false, "Không tìm thấy thông tin tài khoản hợp lệ.", null, null);
        }

        // Xác thực lại mật khẩu gốc trong DB để đảm bảo chính chủ thực hiện nâng quyền Seller
        if (!VerifyPasswordInternal(user, model.CurrentPassword, out _))
        {
            return (false, "Mật khẩu xác nhận không chính xác.", null, null);
        }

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
                        FullName = model.FullName.Trim(),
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
                    defaultAddress.FullName = model.FullName.Trim();
                    defaultAddress.Phone = model.Phone.Trim();
                    defaultAddress.Street = model.Street.Trim();
                    defaultAddress.City = model.City.Trim();
                    defaultAddress.State = model.City.Trim();
                    defaultAddress.Country = "Việt Nam";
                    defaultAddress.IsDefault = true;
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
}
