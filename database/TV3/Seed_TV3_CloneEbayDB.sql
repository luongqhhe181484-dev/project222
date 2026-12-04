-- Dữ liệu TV3 cho schema SQL Server gốc. Chạy toàn bộ file trong SSMS.
USE [CloneEbayDB];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

IF DB_NAME() <> N'CloneEbayDB'
    THROW 51100, N'Chọn đúng CloneEbayDB trước khi chạy.', 1;

-- Nếu shop đã có tài khoản, có thể nhập email của shop ở đây.
DECLARE @sellerEmail nvarchar(100) = NULL;
DECLARE @now datetime = GETUTCDATE();
DECLARE @seller int, @lock int;

-- Marker nằm trong description vì schema gốc không có cột SKU.
DECLARE @items TABLE (
    marker nvarchar(50) PRIMARY KEY, title nvarchar(255), category nvarchar(100),
    price decimal(10,2), initialStock int
);
INSERT INTO @items VALUES
(N'TV3-SEED-01', N'Sổ tay A5 chấm bi', N'Văn phòng phẩm', 65000, 35),
(N'TV3-SEED-02', N'Bút máy ngòi EF', N'Văn phòng phẩm', 145000, 1),
(N'TV3-SEED-03', N'Bộ bút đánh dấu 6 màu', N'Văn phòng phẩm', 59000, 18),
(N'TV3-SEED-04', N'Giấy ghi chú pastel', N'Văn phòng phẩm', 22000, 0),
(N'TV3-SEED-05', N'Giá đỡ laptop nhôm', N'Phụ kiện công nghệ', 249000, 9),
(N'TV3-SEED-06', N'Chuột không dây M2', N'Phụ kiện công nghệ', 189000, 7),
(N'TV3-SEED-07', N'Cáp sạc USB-C 1 mét', N'Phụ kiện công nghệ', 79000, 50),
(N'TV3-SEED-08', N'Tấm lót chuột vải', N'Phụ kiện công nghệ', 49000, 24),
(N'TV3-SEED-09', N'Bình nước inox 500 ml', N'Đồ dùng cá nhân', 159000, 12),
(N'TV3-SEED-10', N'Túi vải canvas', N'Đồ dùng cá nhân', 89000, 3),
(N'TV3-SEED-11', N'Ví đựng thẻ mini', N'Đồ dùng cá nhân', 75000, 16),
(N'TV3-SEED-12', N'Ô gấp chống nắng', N'Đồ dùng cá nhân', 129000, 6);

DECLARE @offers TABLE (
    marker nvarchar(50), code nvarchar(50) PRIMARY KEY, pct decimal(5,2),
    startDay int, endDay int, maxUsage int
);
INSERT INTO @offers VALUES
(N'TV3-SEED-01', N'SOTAY10', 10, -1, 30, 100),
(N'TV3-SEED-02', N'BUT15', 15, -1, 30, 10),
(N'TV3-SEED-03', N'LUOTCUOI', 20, -1, 30, 1),
(N'TV3-SEED-05', N'HETHAN', 25, -14, -1, 20),
(N'TV3-SEED-06', N'SAPMO', 12, 2, 16, 30),
(N'TV3-SEED-09', N'BINH10', 10, -1, 30, 3);

DECLARE @ids TABLE(marker nvarchar(50) PRIMARY KEY, productId int UNIQUE);
BEGIN TRY
    BEGIN TRANSACTION;
    EXEC @lock = sys.sp_getapplock @Resource=N'TV3-Seller-Seed-v1',
        @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=15000;
    IF @lock < 0 THROW 51101, N'Chưa lấy được khóa nạp dữ liệu. Hãy chạy lại.', 1;

    IF @sellerEmail IS NOT NULL
    BEGIN
        SELECT @seller=id FROM dbo.[User] WHERE email=@sellerEmail AND role IN (N'Seller',N'VerifiedSeller');
        IF @seller IS NULL THROW 51102,N'Không tìm thấy seller theo email đã nhập.',1;
    END
    ELSE
    BEGIN
        IF (SELECT COUNT(*) FROM dbo.[User] WHERE username=N'seller' AND role IN (N'Seller',N'VerifiedSeller'))>1
            THROW 51103,N'Có nhiều tài khoản seller cùng tên. Điền @sellerEmail ở đầu file.',1;
        SELECT @seller=id FROM dbo.[User] WHERE username=N'seller' AND role IN (N'Seller',N'VerifiedSeller');
        IF @seller IS NULL
        BEGIN
            SELECT @seller=id FROM dbo.[User] WHERE email=N'seed-tv3@example.invalid' AND role IN (N'Seller',N'VerifiedSeller');
            IF @seller IS NULL
            BEGIN
                INSERT dbo.[User](username,email,role) VALUES(N'tv3_seed',N'seed-tv3@example.invalid',N'Seller');
                SET @seller=CONVERT(int,SCOPE_IDENTITY());
            END;
        END;
    END;

    INSERT dbo.Category(name)
    SELECT DISTINCT i.category FROM @items i
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Category c WHERE c.name=i.category);

    INSERT dbo.Product(sellerId,categoryId,title,description,price,isAuction)
    SELECT @seller,(SELECT MIN(c.id) FROM dbo.Category c WHERE c.name=i.category),
           i.title,i.marker,i.price,0
    FROM @items i WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Product p WHERE p.sellerId=@seller AND p.description=i.marker
    );

    INSERT @ids(marker,productId)
    SELECT i.marker,p.id FROM @items i JOIN dbo.Product p
        ON p.sellerId=@seller AND p.description=i.marker;

    INSERT dbo.Inventory(productId,quantity,lastUpdated)
    SELECT k.productId,i.initialStock,@now FROM @ids k JOIN @items i ON i.marker=k.marker
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Inventory v WHERE v.productId=k.productId);

    INSERT dbo.Coupon(productId,code,discountPercent,startDate,endDate,maxUsage)
    SELECT k.productId,o.code,o.pct,DATEADD(day,o.startDay,@now),DATEADD(day,o.endDay,@now),
           o.maxUsage
    FROM @offers o JOIN @ids k ON k.marker=o.marker
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Coupon c WHERE c.productId=k.productId AND c.code=o.code);
    COMMIT;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK;
    THROW;
END CATCH;

SELECT DB_NAME() AS TenDatabase,id AS SellerId,username AS TenSeller,email AS Email FROM dbo.[User] WHERE id=@seller;

-- Kết quả 1: 12 sản phẩm mẫu cùng số tồn hiện tại của shop.
SELECT p.id AS ProductId,p.title AS SanPham,c.name AS DanhMuc,p.price AS Gia,v.quantity AS TonKho
FROM @ids k JOIN dbo.Product p ON p.id=k.productId
JOIN dbo.Inventory v ON v.productId=p.id LEFT JOIN dbo.Category c ON c.id=p.categoryId
ORDER BY k.marker;

-- Kết quả 2: 6 voucher và giới hạn số lần dùng theo schema gốc.
SELECT c.code AS Ma,p.title AS SanPham,c.discountPercent AS PhanTramGiam,
       c.maxUsage AS GioiHanLuotDung,
       CASE WHEN @now<c.startDate THEN N'Chưa bắt đầu'
            WHEN @now>=c.endDate THEN N'Hết hạn'
            ELSE N'Trong thời hạn' END AS ThoiHan
FROM @offers o JOIN @ids k ON k.marker=o.marker
JOIN dbo.Product p ON p.id=k.productId
JOIN dbo.Coupon c ON c.productId=k.productId AND c.code=o.code
ORDER BY k.marker;
