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

            await EnsureSeedUserAsync(
                db,
                hasher,
                username: "seller_unverified",
                email: "unverified@sellerhub.vn",
                plainPassword: "Password@123",
                role: "Seller",
                fullName: "Phạm Chờ Duyệt",
                phone: "0944556677",
                storeName: "Shop Chưa Xác Minh");

            await EnsureSeedUserAsync(
                db,
                hasher,
                username: "guest",
                email: "guest@sellerhub.vn",
                plainPassword: "Password@123",
                role: "Buyer",
                fullName: "Khách Mới",
                phone: "0955667788",
                storeName: null);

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
END

IF OBJECT_ID('dbo.SellerVerification', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.[SellerVerification] (
        [id] INT IDENTITY(1,1) PRIMARY KEY,
        [userId] INT NOT NULL FOREIGN KEY REFERENCES dbo.[User](id),
        [fullNameOnId] NVARCHAR(100) NOT NULL,
        [nationalIdNumber] VARCHAR(12) NOT NULL UNIQUE,
        [dateOfBirth] DATE NOT NULL,
        [idExpiryDate] DATE NOT NULL,
        [idFrontImageUrl] NVARCHAR(255) NOT NULL,
        [idBackImageUrl] NVARCHAR(255) NOT NULL,
        [bankAccountHolderName] NVARCHAR(100) NOT NULL,
        [bankAccountNumber] VARCHAR(30) NOT NULL,
        [bankSwiftCode] VARCHAR(11) NOT NULL,
        [verifiedAt] DATETIME DEFAULT GETDATE()
    );
END

-- Tự động bổ sung các cột mới của Bid, Product và bảng BestOffer (TV2)
IF COL_LENGTH('dbo.Bid', 'maxAmount') IS NULL
    ALTER TABLE dbo.[Bid] ADD [maxAmount] DECIMAL(10, 2) NULL;

IF COL_LENGTH('dbo.Product', 'startPrice') IS NULL
    ALTER TABLE dbo.[Product] ADD [startPrice] DECIMAL(10, 2) NULL;
IF COL_LENGTH('dbo.Product', 'reservePrice') IS NULL
    ALTER TABLE dbo.[Product] ADD [reservePrice] DECIMAL(10, 2) NULL;
IF COL_LENGTH('dbo.Product', 'allowBestOffer') IS NULL
    ALTER TABLE dbo.[Product] ADD [allowBestOffer] BIT NULL;
IF COL_LENGTH('dbo.Product', 'minOfferPercent') IS NULL
    ALTER TABLE dbo.[Product] ADD [minOfferPercent] INT NULL;
IF COL_LENGTH('dbo.Product', 'condition') IS NULL
    ALTER TABLE dbo.[Product] ADD [condition] NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Product', 'auctionDurationDays') IS NULL
    ALTER TABLE dbo.[Product] ADD [auctionDurationDays] INT NULL;
IF COL_LENGTH('dbo.Product', 'autoAcceptPercent') IS NULL
    ALTER TABLE dbo.[Product] ADD [autoAcceptPercent] INT NULL;
IF COL_LENGTH('dbo.Product', 'returnPolicy') IS NULL
    ALTER TABLE dbo.[Product] ADD [returnPolicy] NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Product', 'shippingType') IS NULL
    ALTER TABLE dbo.[Product] ADD [shippingType] NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Product', 'shippingCost') IS NULL
    ALTER TABLE dbo.[Product] ADD [shippingCost] DECIMAL(10, 2) NULL;
IF COL_LENGTH('dbo.Product', 'publishAt') IS NULL
    ALTER TABLE dbo.[Product] ADD [publishAt] DATETIME NULL;
IF COL_LENGTH('dbo.Product', 'adRate') IS NULL
    ALTER TABLE dbo.[Product] ADD [adRate] DECIMAL(5, 2) NULL;
IF COL_LENGTH('dbo.Product', 'requireImmediatePayment') IS NULL
    ALTER TABLE dbo.[Product] ADD [requireImmediatePayment] BIT NULL;
IF COL_LENGTH('dbo.Product', 'listingExpiresAt') IS NULL
    ALTER TABLE dbo.[Product] ADD [listingExpiresAt] DATETIME NULL;

IF OBJECT_ID('dbo.BestOffer', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.[BestOffer] (
        [id] INT IDENTITY(1,1) PRIMARY KEY,
        [productId] INT NULL FOREIGN KEY REFERENCES dbo.[Product](id),
        [buyerId] INT NULL FOREIGN KEY REFERENCES dbo.[User](id),
        [offerAmount] DECIMAL(10, 2) NULL,
        [status] NVARCHAR(20) NULL DEFAULT 'Pending',
        [counterAmount] DECIMAL(10, 2) NULL,
        [buyerNote] NVARCHAR(500) NULL,
        [sellerNote] NVARCHAR(500) NULL,
        [createdAt] DATETIME NULL DEFAULT GETDATE(),
        [expiresAt] DATETIME NULL,
        [respondedAt] DATETIME NULL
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

        // Bổ sung bản ghi Payment mẫu cho các đơn hàng chưa có thông tin thanh toán
        var ordersWithoutPayment = await db.OrderTables
            .Where(o => !db.Payments.Any(p => p.OrderId == o.Id))
            .ToListAsync();

        if (ordersWithoutPayment.Any())
        {
            foreach (var ord in ordersWithoutPayment)
            {
                var isDelivered = string.Equals(ord.Status, "Delivered", StringComparison.OrdinalIgnoreCase);
                var isFailed = string.Equals(ord.Status, "Failed", StringComparison.OrdinalIgnoreCase);
                db.Payments.Add(new Payment
                {
                    OrderId = ord.Id,
                    UserId = ord.BuyerId,
                    Amount = ord.TotalPrice ?? 0m,
                    Method = isDelivered ? "VNPay" : "COD",
                    Status = isDelivered ? "Paid" : (isFailed ? "Failed" : "Pending"),
                    PaidAt = isDelivered ? (ord.OrderDate ?? DateTime.UtcNow) : null
                });
            }
            await db.SaveChangesAsync();
        }

        // Bổ sung Coupon mẫu cho sản phẩm của nguyenseller nếu chưa có
        var firstSellerProduct = await db.Products.FirstOrDefaultAsync(p => p.SellerId == seller1.Id);
        if (firstSellerProduct != null && !await db.Coupons.AnyAsync(c => c.ProductId == firstSellerProduct.Id))
        {
            var now = DateTime.UtcNow;
            if (!await db.Coupons.AnyAsync(c => c.Code == "GIAM10PRO"))
            {
                db.Coupons.Add(new Coupon
                {
                    Code = "GIAM10PRO",
                    DiscountPercent = 10,
                    StartDate = now.AddDays(-3),
                    EndDate = now.AddDays(30),
                    MaxUsage = 50,
                    ProductId = firstSellerProduct.Id
                });
            }
            if (!await db.Coupons.AnyAsync(c => c.Code == "FLASH20"))
            {
                db.Coupons.Add(new Coupon
                {
                    Code = "FLASH20",
                    DiscountPercent = 20,
                    StartDate = now.AddDays(-1),
                    EndDate = now.AddDays(14),
                    MaxUsage = 20,
                    ProductId = firstSellerProduct.Id
                });
            }
            await db.SaveChangesAsync();
        }

        // Cập nhật ảnh cho các sản phẩm mẫu chưa có ảnh + bổ sung thêm sản phẩm phong phú cho trang Home
        var imageMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Tai nghe Bluetooth Pro ANC"] = "/images/products/headphones.svg",
            ["Bàn phím cơ không dây 75%"] = "/images/products/keyboard.svg",
            ["Chuột công thái học Silent"] = "/images/products/mouse.svg",
            ["Loa mini di động (Shop khác)"] = "/images/products/speaker.svg"
        };

        var existingProducts = await db.Products.ToListAsync();
        var updatedImg = false;
        foreach (var prod in existingProducts)
        {
            if (string.IsNullOrWhiteSpace(prod.Images) && prod.Title != null && imageMap.TryGetValue(prod.Title, out var imgPath))
            {
                prod.Images = imgPath;
                updatedImg = true;
            }
        }
        if (updatedImg)
        {
            await db.SaveChangesAsync();
        }

        var extraCatalog = new[]
        {
            new { Title = "Giày thể thao Urban Runner", Desc = "Đế êm thoáng khí, phong cách năng động hằng ngày.", Price = 1490000m, Img = "/images/products/sneaker.jpg", SellerId = seller1.Id, Qty = 25 },
            new { Title = "Đồng hồ thông minh MAVIO Watch", Desc = "Màn hình AMOLED, đo nhịp tim và thông báo cuộc gọi.", Price = 2390000m, Img = "/images/products/smartwatch.jpg", SellerId = seller1.Id, Qty = 14 },
            new { Title = "Laptop Ultrabook 14 Pro", Desc = "Thiết kế nhôm nguyên khối mỏng nhẹ, pin 12 giờ.", Price = 16900000m, Img = "/images/products/laptop.svg", SellerId = seller2.Id, Qty = 8 },
            new { Title = "Máy pha cà phê Espresso Mini", Desc = "Áp suất 15 bar pha cà phê chuẩn vị tại nhà.", Price = 2150000m, Img = "/images/products/coffeemaker.svg", SellerId = seller2.Id, Qty = 12 }
        };

        foreach (var item in extraCatalog)
        {
            if (!await db.Products.AnyAsync(p => p.Title == item.Title))
            {
                var p = new Product
                {
                    SellerId = item.SellerId,
                    CategoryId = catId,
                    Title = item.Title,
                    Description = item.Desc,
                    Price = item.Price,
                    IsAuction = false,
                    Images = item.Img
                };
                db.Products.Add(p);
                await db.SaveChangesAsync();
                db.Inventories.Add(new Inventory
                {
                    ProductId = p.Id,
                    Quantity = item.Qty,
                    LastUpdated = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
            }
        }
    }
}
