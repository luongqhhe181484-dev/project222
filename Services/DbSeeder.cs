using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;

namespace SellerPlatform.Services;

/// <summary>
/// Khởi tạo sẵn tài khoản mẫu trong CSDL với mật khẩu đã được Hash chuẩn PBKDF2
/// </summary>
public static class DbSeeder
{
    public static async Task SeedUsersAsync(IServiceProvider services, ILogger logger)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CloneEbayDbContext>();

        try
        {
            // Tự động tạo CSDL CloneEbayDB và các bảng nếu máy chưa chạy file SQL
            await db.Database.EnsureCreatedAsync();

            await RunOrderScriptAsync(db, "OrderFulfillment");

            var hasher = new PasswordHasher<User>();

            await EnsureSeedUserAsync(
                db,
                hasher,
                username: "nguyenseller",
                email: "seller@sellerhub.vn",
                plainPassword: "Password@123",
                role: "VerifiedSeller",
                fullName: "Nguyễn Seller",
                phone: "0901234567",
                storeName: "Nguyễn Seller Official");

            await EnsureSeedUserAsync(
                db,
                hasher,
                username: "khachhang01",
                email: "buyer@sellerhub.vn",
                plainPassword: "Password@123",
                role: "Buyer",
                fullName: "Trần Minh Khách",
                phone: "0987654321",
                storeName: null);

            await EnsureSeedUserAsync(
                db,
                hasher,
                username: "admin",
                email: "admin@sellerhub.vn",
                plainPassword: "Password@123",
                role: "Admin",
                fullName: "Quản Trị Hệ Thống",
                phone: "0912345678",
                storeName: null);

            if (scope.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment()
                && scope.ServiceProvider.GetRequiredService<IConfiguration>().GetValue<bool>("SampleOrders:Enabled"))
                await RunOrderScriptAsync(db, "SampleOrders");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Bỏ qua Seed dữ liệu mẫu do CSDL chưa khởi tạo bảng.");
        }
    }

    private static async Task RunOrderScriptAsync(CloneEbayDbContext db, string scriptName)
    {
        using var stream = typeof(DbSeeder).Assembly
            .GetManifestResourceStream($"SellerPlatform.database.{scriptName}.sql")
            ?? throw new InvalidOperationException($"Missing database script {scriptName}.");
        using var reader = new StreamReader(stream);
        var sql = await reader.ReadToEndAsync();
        await db.Database.CreateExecutionStrategy().ExecuteAsync(() => db.Database.ExecuteSqlRawAsync(sql));
    }

    private static async Task EnsureSeedUserAsync(
        CloneEbayDbContext db,
        PasswordHasher<User> hasher,
        string username,
        string email,
        string plainPassword,
        string role,
        string fullName,
        string phone,
        string? storeName)
    {
        var existingUser = await db.Users
            .Include(u => u.Addresses)
            .Include(u => u.Stores)
            .FirstOrDefaultAsync(u => u.Email == email || u.Username == username);

        if (existingUser == null)
        {
            var newUser = new User
            {
                Username = username,
                Email = email,
                Role = role
            };
            newUser.Password = hasher.HashPassword(newUser, plainPassword);

            db.Users.Add(newUser);
            await db.SaveChangesAsync();

            db.Addresses.Add(new Address
            {
                UserId = newUser.Id,
                FullName = fullName,
                Phone = phone,
                Street = "123 Đường Cầu Giấy",
                City = "Hà Nội",
                State = "Hà Nội",
                Country = "Việt Nam",
                IsDefault = true
            });

            if (!string.IsNullOrWhiteSpace(storeName))
            {
                db.Stores.Add(new Store
                {
                    SellerId = newUser.Id,
                    StoreName = storeName,
                    Description = "Gian hàng chính hãng trên SellerHub"
                });
            }

            await db.SaveChangesAsync();
            return;
        }

        // Nếu tài khoản đã tồn tại trong DB nhưng mật khẩu đang lưu dạng chữ thường (chưa Hash) -> cập nhật sang Hash
        var needsHash = string.IsNullOrWhiteSpace(existingUser.Password);
        if (!needsHash)
        {
            try
            {
                var check = hasher.VerifyHashedPassword(existingUser, existingUser.Password!, plainPassword);
                if (check == PasswordVerificationResult.Failed && existingUser.Password == plainPassword)
                {
                    needsHash = true;
                }
            }
            catch (FormatException)
            {
                // Chuỗi trong DB không phải Base64 Hash hợp lệ -> băm lại mật khẩu chuẩn
                needsHash = true;
            }
        }

        if (needsHash)
        {
            existingUser.Password = hasher.HashPassword(existingUser, plainPassword);
            await db.SaveChangesAsync();
        }
    }
}
