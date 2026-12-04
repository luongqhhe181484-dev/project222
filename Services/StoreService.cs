using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;

namespace SellerPlatform.Services;

public class StoreService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private const long MaxImageBytes = 5 * 1024 * 1024; // 5 MB

    private readonly CloneEbayDbContext _db;
    private readonly IWebHostEnvironment _env;

    public StoreService(CloneEbayDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task<StoreProfileViewModel?> GetSellerProfileAsync(int sellerId)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Stores)
            .Include(u => u.Addresses)
            .Include(u => u.Feedbacks)
            .FirstOrDefaultAsync(u => u.Id == sellerId);

        if (user == null)
        {
            return null;
        }

        var store = user.Stores.FirstOrDefault();
        var address = user.Addresses.FirstOrDefault(a => a.IsDefault == true) ?? user.Addresses.FirstOrDefault();
        var feedback = user.Feedbacks.FirstOrDefault();

        var totalProducts = await _db.Products
            .AsNoTracking()
            .CountAsync(p => p.SellerId == sellerId);

        var reviewStats = await _db.Reviews
            .AsNoTracking()
            .Where(r => r.Product != null && r.Product.SellerId == sellerId && r.Rating != null)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Count = g.Count(),
                Avg = g.Average(r => (double)r.Rating!.Value),
                Positive = g.Count(r => r.Rating >= 4)
            })
            .FirstOrDefaultAsync();

        var totalReviews = feedback?.TotalReviews ?? reviewStats?.Count ?? 0;
        var avgRating = feedback?.AverageRating ?? (reviewStats != null ? (decimal)Math.Round(reviewStats.Avg, 1) : 5.0m);
        var positiveRate = feedback?.PositiveRate
                           ?? (reviewStats != null && reviewStats.Count > 0
                               ? Math.Round((decimal)reviewStats.Positive * 100 / reviewStats.Count, 0)
                               : 98m);

        return new StoreProfileViewModel
        {
            StoreId = store?.Id ?? 0,
            SellerId = user.Id,
            Username = user.Username,
            Email = user.Email,
            IsVerifiedSeller = string.Equals(user.Role, "VerifiedSeller", StringComparison.OrdinalIgnoreCase),
            TotalProducts = totalProducts,
            AverageRating = avgRating,
            TotalReviews = totalReviews,
            PositiveRate = positiveRate,
            StoreName = store?.StoreName ?? (!string.IsNullOrWhiteSpace(user.Username) ? $"{user.Username} Store" : "Gian hàng của tôi"),
            Description = store?.Description,
            CurrentAvatarUrl = user.AvatarUrl,
            CurrentBannerUrl = store?.BannerImageUrl,
            ContactName = address?.FullName ?? user.Username,
            Phone = address?.Phone,
            Street = address?.Street,
            City = address?.City
        };
    }

    /// <summary>
    /// Chỉ cập nhật hoặc xóa Banner (không làm thay đổi Avatar, Tên hay Mô tả)
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage)> UpdateBannerAsync(int sellerId, IFormFile? bannerFile, bool remove)
    {
        var user = await _db.Users.Include(u => u.Stores).FirstOrDefaultAsync(u => u.Id == sellerId);
        if (user == null)
        {
            return (false, "Không tìm thấy tài khoản Người bán.");
        }

        string? newBannerUrl = null;
        if (!remove)
        {
            if (bannerFile == null || bannerFile.Length == 0)
            {
                return (false, "Vui lòng chọn ảnh bìa hợp lệ.");
            }

            var (ok, urlOrError) = await SaveImageSafelyAsync(bannerFile, "banners");
            if (!ok)
            {
                return (false, urlOrError);
            }
            newBannerUrl = urlOrError;
        }

        var store = EnsureStoreEntity(user);
        store.BannerImageUrl = remove ? null : newBannerUrl;
        await _db.SaveChangesAsync();

        return (true, null);
    }

    /// <summary>
    /// Chỉ cập nhật hoặc xóa Avatar / Logo Shop (không làm thay đổi Banner hay Mô tả)
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage, User? UpdatedUser, Store? Store)> UpdateAvatarAsync(
        int sellerId,
        IFormFile? avatarFile,
        bool remove)
    {
        var user = await _db.Users.Include(u => u.Stores).FirstOrDefaultAsync(u => u.Id == sellerId);
        if (user == null)
        {
            return (false, "Không tìm thấy tài khoản Người bán.", null, null);
        }

        string? newAvatarUrl = null;
        if (!remove)
        {
            if (avatarFile == null || avatarFile.Length == 0)
            {
                return (false, "Vui lòng chọn ảnh đại diện hợp lệ.", null, null);
            }

            var (ok, urlOrError) = await SaveImageSafelyAsync(avatarFile, "avatars");
            if (!ok)
            {
                return (false, urlOrError, null, null);
            }
            newAvatarUrl = urlOrError;
        }

        user.AvatarUrl = remove ? null : newAvatarUrl;
        await _db.SaveChangesAsync();

        return (true, null, user, user.Stores.FirstOrDefault());
    }

    /// <summary>
    /// Chỉ cập nhật Tên Gian hàng hoặc Mô tả (giữ nguyên các phần không sửa)
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage, User? UpdatedUser, Store? UpdatedStore)> UpdateStoreInfoAsync(
        int sellerId,
        string? storeName,
        string? description,
        bool updateName,
        bool updateDescription)
    {
        var user = await _db.Users.Include(u => u.Stores).FirstOrDefaultAsync(u => u.Id == sellerId);
        if (user == null)
        {
            return (false, "Không tìm thấy tài khoản Người bán.", null, null);
        }

        var store = EnsureStoreEntity(user);

        if (updateName)
        {
            var trimmedName = storeName?.Trim() ?? string.Empty;
            if (trimmedName.Length < 3 || trimmedName.Length > 100)
            {
                return (false, "Tên Gian hàng cần từ 3 đến 100 ký tự.", null, null);
            }
            store.StoreName = trimmedName;
        }

        if (updateDescription)
        {
            var trimmedDesc = description?.Trim();
            if (trimmedDesc != null && trimmedDesc.Length > 1000)
            {
                return (false, "Mô tả cửa hàng không được vượt quá 1000 ký tự.", null, null);
            }
            store.Description = trimmedDesc;
        }

        await _db.SaveChangesAsync();
        return (true, null, user, store);
    }

    private Store EnsureStoreEntity(User user)
    {
        var store = user.Stores.FirstOrDefault();
        if (store == null)
        {
            store = new Store
            {
                SellerId = user.Id,
                StoreName = !string.IsNullOrWhiteSpace(user.Username) ? $"{user.Username} Store" : "Gian hàng của tôi"
            };
            _db.Stores.Add(store);
        }
        return store;
    }

    private async Task<(bool Ok, string Value)> SaveImageSafelyAsync(IFormFile file, string subFolder)
    {
        if (file.Length > MaxImageBytes)
        {
            return (false, "Kích thước ảnh không được vượt quá 5MB.");
        }

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
        {
            return (false, "Chỉ hỗ trợ định dạng ảnh .jpg, .jpeg, .png hoặc .webp.");
        }

        var uploadDir = Path.Combine(_env.WebRootPath, "uploads", subFolder);
        Directory.CreateDirectory(uploadDir);

        var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(uploadDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return (true, $"/uploads/{subFolder}/{fileName}");
    }
}
