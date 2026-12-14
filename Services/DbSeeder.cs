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
            await EnsureSchemaUpdatesAsync(db);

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

            await EnsureSeedUserAsync(
                db,
                hasher,
                username: "seller2",
                email: "seller2@sellerhub.vn",
                plainPassword: "Password@123",
                role: "VerifiedSeller",
                fullName: "Lê Shop Phụ",
                phone: "0933445566",
                storeName: "Lê Tech Store");

            await EnsureSampleDataAsync(db);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Bỏ qua Seed dữ liệu mẫu do CSDL chưa khởi tạo bảng.");
        }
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

    private static async Task EnsureSchemaUpdatesAsync(CloneEbayDbContext db)
    {
        // Dùng chung bản nâng cấp cho CSDL đã tạo bằng SQL hoặc EnsureCreated.
        await using var schema = typeof(DbSeeder).Assembly.GetManifestResourceStream("OrderFulfillment.sql")!;
        using var reader = new StreamReader(schema);
        await db.Database.ExecuteSqlRawAsync(await reader.ReadToEndAsync());

        const string sql = @"
IF COL_LENGTH('dbo.Review', 'sellerReply') IS NULL
    ALTER TABLE dbo.[Review] ADD [sellerReply] NVARCHAR(MAX) NULL;
IF COL_LENGTH('dbo.Review', 'repliedAt') IS NULL
    ALTER TABLE dbo.[Review] ADD [repliedAt] DATETIME NULL;

IF COL_LENGTH('dbo.Dispute', 'createdAt') IS NULL
    ALTER TABLE dbo.[Dispute] ADD [createdAt] DATETIME NULL DEFAULT GETDATE();
IF COL_LENGTH('dbo.Dispute', 'adminResult') IS NULL
    ALTER TABLE dbo.[Dispute] ADD [adminResult] NVARCHAR(MAX) NULL;
IF COL_LENGTH('dbo.Dispute', 'resolvedByAdmin') IS NULL
    ALTER TABLE dbo.[Dispute] ADD [resolvedByAdmin] BIT NULL DEFAULT 0;

IF OBJECT_ID('dbo.SystemFeedback', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.[SystemFeedback] (
        [id] INT IDENTITY(1,1) PRIMARY KEY,
        [sellerId] INT NOT NULL FOREIGN KEY REFERENCES dbo.[User](id),
        [title] NVARCHAR(200) NOT NULL,
        [category] NVARCHAR(50) NOT NULL,
        [content] NVARCHAR(MAX) NOT NULL,
        [status] NVARCHAR(30) DEFAULT 'Submitted',
        [createdAt] DATETIME DEFAULT GETDATE()
    );
END";
        await db.Database.ExecuteSqlRawAsync(sql);
    }

    private static async Task EnsureSampleDataAsync(CloneEbayDbContext db)
    {
        var seller1 = await db.Users.FirstOrDefaultAsync(u => u.Username == "nguyenseller");
        var seller2 = await db.Users.FirstOrDefaultAsync(u => u.Username == "seller2");
        var buyer = await db.Users.Include(u => u.Addresses).FirstOrDefaultAsync(u => u.Username == "khachhang01");

        if (seller1 == null || seller2 == null || buyer == null)
            return;

        if (!await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(
                new Category { Name = "Điện tử & Phụ kiện" },
                new Category { Name = "Thời trang" },
                new Category { Name = "Gia dụng" }
            );
            await db.SaveChangesAsync();
        }

        var catId = await db.Categories.Select(c => c.Id).FirstAsync();

        if (!await db.Products.AnyAsync(p => p.SellerId == seller1.Id))
        {
            var p1 = new Product
            {
                SellerId = seller1.Id,
                CategoryId = catId,
                Title = "Tai nghe Bluetooth Pro ANC",
                Description = "Tai nghe chống ồn chủ động, pin 30 giờ.",
                Price = 1250000m,
                IsAuction = false
            };
            var p2 = new Product
            {
                SellerId = seller1.Id,
                CategoryId = catId,
                Title = "Bàn phím cơ không dây 75%",
                Description = "Switch tactile, kết nối 3 chế độ.",
                Price = 1850000m,
                IsAuction = false
            };
            var p3 = new Product
            {
                SellerId = seller1.Id,
                CategoryId = catId,
                Title = "Chuột công thái học Silent",
                Description = "Cảm biến 4000 DPI, pin sạc Type-C.",
                Price = 490000m,
                IsAuction = false
            };
            var pOther = new Product
            {
                SellerId = seller2.Id,
                CategoryId = catId,
                Title = "Loa mini di động (Shop khác)",
                Description = "Sản phẩm thuộc seller2 để kiểm tra cách ly dữ liệu.",
                Price = 650000m,
                IsAuction = false
            };

            db.Products.AddRange(p1, p2, p3, pOther);
            await db.SaveChangesAsync();

            db.Inventories.AddRange(
                new Inventory { ProductId = p1.Id, Quantity = 45, LastUpdated = DateTime.UtcNow },
                new Inventory { ProductId = p2.Id, Quantity = 3, LastUpdated = DateTime.UtcNow },
                new Inventory { ProductId = p3.Id, Quantity = 20, LastUpdated = DateTime.UtcNow },
                new Inventory { ProductId = pOther.Id, Quantity = 15, LastUpdated = DateTime.UtcNow }
            );
            await db.SaveChangesAsync();

            var buyerAddressId = buyer.Addresses.FirstOrDefault()?.Id;
            var now = DateTime.UtcNow;

            var o1 = new OrderTable { BuyerId = buyer.Id, AddressId = buyerAddressId, OrderDate = now.AddDays(-1), TotalPrice = 1250000m, Status = "Delivered" };
            var o2 = new OrderTable { BuyerId = buyer.Id, AddressId = buyerAddressId, OrderDate = now.AddDays(-8), TotalPrice = 3700000m, Status = "Delivered" };
            var o3 = new OrderTable { BuyerId = buyer.Id, AddressId = buyerAddressId, OrderDate = now.AddMonths(-1), TotalPrice = 980000m, Status = "Delivered" };
            var o4 = new OrderTable { BuyerId = buyer.Id, AddressId = buyerAddressId, OrderDate = now.AddDays(-2), TotalPrice = 1850000m, Status = "Shipping" };
            var o5 = new OrderTable { BuyerId = buyer.Id, AddressId = buyerAddressId, OrderDate = now, TotalPrice = 490000m, Status = "Pending" };
            var o6 = new OrderTable { BuyerId = buyer.Id, AddressId = buyerAddressId, OrderDate = now.AddDays(-5), TotalPrice = 490000m, Status = "Failed" };
            var oOther = new OrderTable { BuyerId = buyer.Id, AddressId = buyerAddressId, OrderDate = now.AddDays(-3), TotalPrice = 650000m, Status = "Delivered" };

            db.OrderTables.AddRange(o1, o2, o3, o4, o5, o6, oOther);
            await db.SaveChangesAsync();
            db.Payments.Add(new Payment
            {
                OrderId = o5.Id, UserId = buyer.Id, Amount = o5.TotalPrice, Method = "Demo",
                Status = "Paid", PaidAt = now, ReleaseStatus = "Held"
            });

            db.OrderItems.AddRange(
                new OrderItem { OrderId = o1.Id, ProductId = p1.Id, Quantity = 1, UnitPrice = p1.Price },
                new OrderItem { OrderId = o2.Id, ProductId = p2.Id, Quantity = 2, UnitPrice = p2.Price },
                new OrderItem { OrderId = o3.Id, ProductId = p3.Id, Quantity = 2, UnitPrice = p3.Price },
                new OrderItem { OrderId = o4.Id, ProductId = p2.Id, Quantity = 1, UnitPrice = p2.Price },
                new OrderItem { OrderId = o5.Id, ProductId = p3.Id, Quantity = 1, UnitPrice = p3.Price },
                new OrderItem { OrderId = o6.Id, ProductId = p3.Id, Quantity = 1, UnitPrice = p3.Price },
                new OrderItem { OrderId = oOther.Id, ProductId = pOther.Id, Quantity = 1, UnitPrice = pOther.Price }
            );
            await db.SaveChangesAsync();

            if (!await db.Reviews.AnyAsync())
            {
                db.Reviews.AddRange(
                    new Review { ProductId = p1.Id, ReviewerId = buyer.Id, Rating = 5, Comment = "Âm thanh rất hay, chống ồn tốt, đóng gói cẩn thận!", CreatedAt = now.AddDays(-1) },
                    new Review { ProductId = p2.Id, ReviewerId = buyer.Id, Rating = 4, Comment = "Gõ êm, pin trâu, giao hàng hơi chậm một chút.", CreatedAt = now.AddDays(-4), SellerReply = "Cảm ơn bạn đã ủng hộ shop! Shop sẽ cải thiện tốc độ giao hàng ạ.", RepliedAt = now.AddDays(-3) },
                    new Review { ProductId = p3.Id, ReviewerId = buyer.Id, Rating = 2, Comment = "Chuột hơi nhỏ so với tay mình.", CreatedAt = now.AddDays(-6) }
                );
                await db.SaveChangesAsync();
            }

            if (!await db.Disputes.AnyAsync())
            {
                db.Disputes.AddRange(
                    new Dispute
                    {
                        OrderId = o1.Id,
                        RaisedBy = buyer.Id,
                        Description = "Hộp sản phẩm bị móp nhẹ khi nhận hàng, yêu cầu kiểm tra hỗ trợ.",
                        Status = "Open",
                        CreatedAt = now.AddDays(-1),
                        ResolvedByAdmin = false
                    },
                    new Dispute
                    {
                        OrderId = o2.Id,
                        RaisedBy = buyer.Id,
                        Description = "Thiếu dây cáp sạc đi kèm trong hộp bàn phím.",
                        Status = "Resolved",
                        Resolution = "Shop đã gửi bù dây cáp mới qua đơn vận chuyển bổ sung.",
                        AdminResult = "Admin xác nhận người bán đã gửi bù phụ kiện đầy đủ. Khiếu nại được đóng.",
                        ResolvedByAdmin = true,
                        CreatedAt = now.AddDays(-7)
                    },
                    new Dispute
                    {
                        OrderId = oOther.Id,
                        RaisedBy = buyer.Id,
                        Description = "Khiếu nại thuộc shop khác (seller2) - nguyenseller không được phép xem.",
                        Status = "Open",
                        CreatedAt = now.AddDays(-2),
                        ResolvedByAdmin = false
                    }
                );
                await db.SaveChangesAsync();
            }
        }
    }
}
