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
    [title] NVARCHAR(255),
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
    [createdAt] DATETIME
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
    [resolution] NVARCHAR(MAX)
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

-- Order fulfillment schema
-- Run in the application's database. Safe to apply to an existing SellerHub installation.
IF DB_NAME() <> N'CloneEbayDB'
    THROW 50000, 'Select the CloneEbayDB database before running this script.', 1;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @lockResult int;
EXEC @lockResult = sys.sp_getapplock @Resource = N'SellerHub.OrderFulfillment.Schema',
    @LockMode = 'Exclusive', @LockOwner = 'Transaction';
IF @lockResult < 0 THROW 50001, 'Could not lock the order schema.', 1;

IF COL_LENGTH(N'dbo.ShippingInfo', N'sellerId') IS NULL
    ALTER TABLE dbo.ShippingInfo ADD sellerId int NULL REFERENCES dbo.[User](id);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ShippingInfo')
               AND name = N'IX_ShippingInfo_OrderId_SellerId')
    EXEC(N'CREATE UNIQUE INDEX IX_ShippingInfo_OrderId_SellerId ON dbo.ShippingInfo(orderId, sellerId)
           WHERE orderId IS NOT NULL AND sellerId IS NOT NULL');

IF OBJECT_ID(N'dbo.OrderStatusHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderStatusHistory (
        Id int IDENTITY PRIMARY KEY,
        OrderId int NOT NULL REFERENCES dbo.OrderTable(id),
        SellerId int NOT NULL REFERENCES dbo.[User](id),
        FromStatus nvarchar(20) NOT NULL,
        ToStatus nvarchar(20) NOT NULL,
        Note nvarchar(500) NULL,
        ChangedAt datetimeoffset NOT NULL
    );
    CREATE INDEX IX_OrderStatusHistory_OrderId_SellerId_ChangedAt
        ON dbo.OrderStatusHistory(OrderId, SellerId, ChangedAt);
END;
-- Bổ sung cột đã được sử dụng trong Dispute.cs, nếu schema cũ chưa có.
IF COL_LENGTH(N'dbo.Dispute', N'createdAt') IS NULL
    ALTER TABLE dbo.Dispute ADD createdAt datetime NULL;
COMMIT TRANSACTION;

GO
