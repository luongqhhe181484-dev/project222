IF DB_ID('CloneEbayDB') IS NULL
BEGIN
    CREATE DATABASE CloneEbayDB;
END
GO

USE CloneEbayDB;
GO

IF OBJECT_ID(N'[User]', N'U') IS NULL
BEGIN
CREATE TABLE [User] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [username] NVARCHAR(100),
    [email] NVARCHAR(100) UNIQUE,
    [password] NVARCHAR(255),
    [role] NVARCHAR(20),
    [avatarURL] NVARCHAR(MAX)
);

CREATE TABLE [Address] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [userId] INT FOREIGN KEY REFERENCES [User](id),
    [fullName] NVARCHAR(100),
    [phone] NVARCHAR(20),
    [street] NVARCHAR(100),
    [city] NVARCHAR(50),
    [state] NVARCHAR(50),
    [country] NVARCHAR(50),
    [isDefault] BIT
);

CREATE TABLE [Category] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [name] NVARCHAR(100)
);

CREATE TABLE [Product] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [title] NVARCHAR(80),
    [description] NVARCHAR(MAX),
    [price] DECIMAL(10,2),
    [images] NVARCHAR(MAX),
    [categoryId] INT FOREIGN KEY REFERENCES [Category](id),
    [sellerId] INT FOREIGN KEY REFERENCES [User](id),
    [isAuction] BIT,
    [auctionEndTime] DATETIME
);

CREATE TABLE [OrderTable] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [buyerId] INT FOREIGN KEY REFERENCES [User](id),
    [addressId] INT FOREIGN KEY REFERENCES [Address](id),
    [orderDate] DATETIME,
    [totalPrice] DECIMAL(10,2),
    [status] NVARCHAR(20)
);

CREATE TABLE [OrderItem] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [orderId] INT FOREIGN KEY REFERENCES [OrderTable](id),
    [productId] INT FOREIGN KEY REFERENCES [Product](id),
    [quantity] INT,
    [unitPrice] DECIMAL(10,2)
);

CREATE TABLE [Payment] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [orderId] INT FOREIGN KEY REFERENCES [OrderTable](id),
    [userId] INT FOREIGN KEY REFERENCES [User](id),
    [amount] DECIMAL(10,2),
    [method] NVARCHAR(50),
    [status] NVARCHAR(20),
    [paidAt] DATETIME
);

CREATE TABLE [ShippingInfo] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [orderId] INT FOREIGN KEY REFERENCES [OrderTable](id),
    [carrier] NVARCHAR(100),
    [trackingNumber] NVARCHAR(100),
    [status] NVARCHAR(50),
    [estimatedArrival] DATETIME
);

CREATE TABLE [ReturnRequest] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [orderId] INT FOREIGN KEY REFERENCES [OrderTable](id),
    [userId] INT FOREIGN KEY REFERENCES [User](id),
    [reason] NVARCHAR(MAX),
    [status] NVARCHAR(20),
    [createdAt] DATETIME
);

CREATE TABLE [Bid] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [productId] INT FOREIGN KEY REFERENCES [Product](id),
    [bidderId] INT FOREIGN KEY REFERENCES [User](id),
    [amount] DECIMAL(10,2),
    [bidTime] DATETIME
);

CREATE TABLE [Review] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [productId] INT FOREIGN KEY REFERENCES [Product](id),
    [reviewerId] INT FOREIGN KEY REFERENCES [User](id),
    [rating] INT,
    [comment] NVARCHAR(MAX),
    [createdAt] DATETIME,
    [sellerReply] NVARCHAR(MAX),
    [repliedAt] DATETIME
);

CREATE TABLE [Message] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [senderId] INT FOREIGN KEY REFERENCES [User](id),
    [receiverId] INT FOREIGN KEY REFERENCES [User](id),
    [content] NVARCHAR(MAX),
    [timestamp] DATETIME
);

CREATE TABLE [Coupon] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [code] NVARCHAR(50),
    [discountPercent] DECIMAL(5,2),
    [startDate] DATETIME,
    [endDate] DATETIME,
    [maxUsage] INT,
    [productId] INT FOREIGN KEY REFERENCES [Product](id)
);

CREATE TABLE [Inventory] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [productId] INT FOREIGN KEY REFERENCES [Product](id),
    [quantity] INT,
    [lastUpdated] DATETIME
);

CREATE TABLE [Feedback] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [sellerId] INT FOREIGN KEY REFERENCES [User](id),
    [averageRating] DECIMAL(3,2),
    [totalReviews] INT,
    [positiveRate] DECIMAL(5,2)
);

CREATE TABLE [Dispute] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [orderId] INT FOREIGN KEY REFERENCES [OrderTable](id),
    [raisedBy] INT FOREIGN KEY REFERENCES [User](id),
    [description] NVARCHAR(MAX),
    [status] NVARCHAR(20),
    [resolution] NVARCHAR(MAX),
    [createdAt] DATETIME DEFAULT GETDATE(),
    [adminResult] NVARCHAR(MAX),
    [resolvedByAdmin] BIT DEFAULT 0
);

CREATE TABLE [SystemFeedback] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [sellerId] INT NOT NULL FOREIGN KEY REFERENCES [User](id),
    [title] NVARCHAR(200) NOT NULL,
    [category] NVARCHAR(50) NOT NULL,
    [content] NVARCHAR(MAX) NOT NULL,
    [status] NVARCHAR(30) DEFAULT 'Submitted',
    [createdAt] DATETIME DEFAULT GETDATE()
);

CREATE TABLE [Store] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [sellerId] INT FOREIGN KEY REFERENCES [User](id),
    [storeName] NVARCHAR(100),
    [description] NVARCHAR(MAX),
    [bannerImageURL] NVARCHAR(MAX)
);
END
GO

-- ============================================================================
-- ESCROW: Thêm 3 cột giữ tiền vào bảng Payment (chạy 1 lần khi upgrade)
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Payment') AND name = 'releaseStatus')
BEGIN
    ALTER TABLE [Payment] ADD [releaseStatus] NVARCHAR(20) NULL;
    ALTER TABLE [Payment] ADD [heldUntil]     DATETIME     NULL;
    ALTER TABLE [Payment] ADD [releasedAt]    DATETIME     NULL;
END
GO

-- ============================================================================
-- BEST OFFER: Bảng lưu offer của buyer gửi cho seller (Best Offer eBay feature)
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM sys.objects WHERE object_id = OBJECT_ID(N'[BestOffer]') AND type = 'U')
BEGIN
    CREATE TABLE [BestOffer] (
        [id]           INT            NOT NULL IDENTITY(1,1) PRIMARY KEY,
        [productId]    INT            NULL,
        [buyerId]      INT            NULL,
        [offerAmount]  DECIMAL(10,2)  NOT NULL,
        [status]       NVARCHAR(20)   NOT NULL DEFAULT 'Pending',
        [counterAmount] DECIMAL(10,2) NULL,
        [buyerNote]    NVARCHAR(500)  NULL,
        [sellerNote]   NVARCHAR(500)  NULL,
        [createdAt]    DATETIME       NOT NULL DEFAULT GETDATE(),
        [expiresAt]    DATETIME       NULL,
        [respondedAt]  DATETIME       NULL,
        CONSTRAINT [FK_BestOffer_Product] FOREIGN KEY ([productId]) REFERENCES [Product]([id]),
        CONSTRAINT [FK_BestOffer_Buyer]   FOREIGN KEY ([buyerId])   REFERENCES [User]([id])
    );
END
GO

-- ALTER TABLE Product: thêm cột hỗ trợ Auction + BestOffer + Scheduled Listing
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Product') AND name = 'startPrice')
BEGIN
    ALTER TABLE [Product] ADD [startPrice]      DECIMAL(10,2) NULL;
    ALTER TABLE [Product] ADD [reservePrice]    DECIMAL(10,2) NULL;
    ALTER TABLE [Product] ADD [allowBestOffer]  BIT           NULL;
    ALTER TABLE [Product] ADD [minOfferPercent] INT           NULL;
    ALTER TABLE [Product] ADD [publishAt]       DATETIME      NULL;
END
GO

-- ALTER TABLE Bid: thêm cột maxAmount để hỗ trợ Proxy Bidding
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Bid') AND name = 'maxAmount')
BEGIN
    ALTER TABLE [Bid] ADD [maxAmount] DECIMAL(10,2) NULL;
END
GO

-- Các Index hỗ trợ Dashboard tải nhanh khi Seller có hàng trăm sản phẩm & đơn hàng
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Product_SellerId')
    CREATE INDEX IX_Product_SellerId ON [Product]([sellerId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Inventory_ProductId')
    CREATE INDEX IX_Inventory_ProductId ON [Inventory]([productId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OrderItem_ProductId')
    CREATE INDEX IX_OrderItem_ProductId ON [OrderItem]([productId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OrderTable_OrderDate')
    CREATE INDEX IX_OrderTable_OrderDate ON [OrderTable]([orderDate]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Review_ProductId')
    CREATE INDEX IX_Review_ProductId ON [Review]([productId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Coupon_ProductId')
    CREATE INDEX IX_Coupon_ProductId ON [Coupon]([productId]);
GO

-- Seed danh mục mặc định nếu chưa có
IF NOT EXISTS (SELECT 1 FROM [Category])
BEGIN
    INSERT INTO [Category] ([name]) VALUES
    (N'Điện thoại - Tablet'),
    (N'Laptop - PC'),
    (N'Điện tử - Điện lạnh'),
    (N'Gia dụng - Nhà cửa'),
    (N'Thời trang - Phụ kiện');
END
GO


-- ============================================================================
-- SEED TÀI KHOẢN MẪU (Mật khẩu gốc: Password@123 - Đã Hash chuẩn PBKDF2-SHA512)
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM [User] WHERE [email] = N'seller@sellerhub.vn')
BEGIN
    INSERT INTO [User] ([username], [email], [password], [role], [avatarURL])
    VALUES (
        N'nguyenseller',
        N'seller@sellerhub.vn',
        N'AQAAAAIAAYagAAAAEOCy9ikJQgFhEm6Q9Y8ES3/49rPGDpBBsD5lLZ0K8xt/LaMx15R3HMyM3a5wUqWadw==',
        N'VerifiedSeller',
        NULL
    );

    DECLARE @SellerId INT = SCOPE_IDENTITY();

    INSERT INTO [Address] ([userId], [fullName], [phone], [street], [city], [state], [country], [isDefault])
    VALUES (@SellerId, N'Nguyễn Seller', N'0901234567', N'123 Đường Cầu Giấy', N'Hà Nội', N'Hà Nội', N'Việt Nam', 1);

    INSERT INTO [Store] ([sellerId], [storeName], [description], [bannerImageURL])
    VALUES (@SellerId, N'Nguyễn Seller Official', N'Gian hàng chính hãng trên SellerHub', NULL);
END
GO

IF NOT EXISTS (SELECT 1 FROM [User] WHERE [email] = N'buyer@sellerhub.vn')
BEGIN
    INSERT INTO [User] ([username], [email], [password], [role], [avatarURL])
    VALUES (
        N'khachhang01',
        N'buyer@sellerhub.vn',
        N'AQAAAAIAAYagAAAAEFolztQWwj8py132DK06AMM3/6RGLUqW0+ute1FAPeG3fDYDC/T0WEohKXsnJxnTrw==',
        N'Buyer',
        NULL
    );

    DECLARE @BuyerId INT = SCOPE_IDENTITY();

    INSERT INTO [Address] ([userId], [fullName], [phone], [street], [city], [state], [country], [isDefault])
    VALUES (@BuyerId, N'Trần Minh Khách', N'0987654321', N'45 Nguyễn Huệ', N'TP. Hồ Chí Minh', N'TP. Hồ Chí Minh', N'Việt Nam', 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM [User] WHERE [email] = N'admin@sellerhub.vn')
BEGIN
    INSERT INTO [User] ([username], [email], [password], [role], [avatarURL])
    VALUES (
        N'admin',
        N'admin@sellerhub.vn',
        N'AQAAAAIAAYagAAAAEGHmYXt9YauNKmsSy9sP6wy9Bj7xyMbT1ctTl8Pk/yH/mlGvDPG25MCiMidJ6xzWxw==',
        N'Admin',
        NULL
    );

    DECLARE @AdminId INT = SCOPE_IDENTITY();

    INSERT INTO [Address] ([userId], [fullName], [phone], [street], [city], [state], [country], [isDefault])
    VALUES (@AdminId, N'Quản Trị Hệ Thống', N'0912345678', N'01 Tràng Tiền', N'Hà Nội', N'Hà Nội', N'Việt Nam', 1);
END
GO


-- ============================================================
-- Migration: eBay Business Logic columns (taido12358 - TV2)
-- Added: 2026-12-14
-- ============================================================

-- Tình trạng sản phẩm (eBay bắt buộc)
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Product') AND name = 'condition')
BEGIN
    ALTER TABLE [Product] ADD [condition] NVARCHAR(20) NULL;
END
GO

-- Thời lượng đấu giá theo ngày (1/3/5/7/10)
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Product') AND name = 'auctionDurationDays')
BEGIN
    ALTER TABLE [Product] ADD [auctionDurationDays] INT NULL;
END
GO

-- Ngưỡng tự động chấp nhận BestOffer (% giá niêm yết)
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Product') AND name = 'autoAcceptPercent')
BEGIN
    ALTER TABLE [Product] ADD [autoAcceptPercent] INT NULL;
END
GO

-- Chính sách trả hàng
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Product') AND name = 'returnPolicy')
BEGIN
    ALTER TABLE [Product] ADD [returnPolicy] NVARCHAR(20) NULL;
END
GO

-- Hình thức vận chuyển
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Product') AND name = 'shippingType')
BEGIN
    ALTER TABLE [Product] ADD [shippingType] NVARCHAR(20) NULL;
END
GO

-- Phí vận chuyển cố định
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Product') AND name = 'shippingCost')
BEGIN
    ALTER TABLE [Product] ADD [shippingCost] DECIMAL(10,2) NULL;
END
GO

-- ============================================================
-- Migration: 6 eBay Business Logic (NV1-NV6) — TV2 taido12358
-- Added: 2026-12-15
-- ============================================================

-- NV2: Promoted Listings — tỷ lệ Ad rate (0–20%)
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Product') AND name = 'adRate')
BEGIN
    ALTER TABLE [Product] ADD [adRate] DECIMAL(5,2) NULL;
END
GO

-- NV4: Require Immediate Payment — bắt buộc thanh toán ngay
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Product') AND name = 'requireImmediatePayment')
BEGIN
    ALTER TABLE [Product] ADD [requireImmediatePayment] BIT NULL;
END
GO

-- NV5: Listing Expiry — Good 'Til Canceled BuyItNow (tự gia hạn 30 ngày khi còn hàng)
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Product') AND name = 'listingExpiresAt')
BEGIN
    ALTER TABLE [Product] ADD [listingExpiresAt] DATETIME NULL;
END
GO

-- NV5: Index hỗ trợ query Ended listings + auto-renew nhanh
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Product_ListingExpiresAt')
    CREATE INDEX IX_Product_ListingExpiresAt ON [Product]([listingExpiresAt]) WHERE [listingExpiresAt] IS NOT NULL;
GO

-- NV4: Mở rộng status cho AwaitingPayment (NVARCHAR(20) → đủ chứa 'AwaitingPayment' = 15 ký tự)
-- Không cần ALTER vì cột status đã là NVARCHAR(20), 'AwaitingPayment' = 15 ký tự fits.
-- Thêm 'Cancelled' vào vòng đời đơn hàng
-- Các giá trị hợp lệ: AwaitingPayment | Pending | Confirmed | Shipping | Delivered | Failed | Cancelled


-- Sync Product.Title: giới hạn 80 ký tự (chuẩn eBay), đồng bộ với Model và ViewModel
ALTER TABLE [Product] ALTER COLUMN [title] NVARCHAR(80);
