-- ============================================================
-- Seed BestOffer cho tài khoản demo chính: seller@sellerhub.vn
-- Chạy file này sau CloneEbayDB.sql và SeedData_Large.sql
-- ============================================================
USE CloneEbayDB;
GO
SET NOCOUNT ON;
GO

DECLARE @sellerId  INT = (SELECT id FROM [User] WHERE email = N'seller@sellerhub.vn');
DECLARE @buyerId   INT = (SELECT id FROM [User] WHERE email = N'buyer@sellerhub.vn');
DECLARE @addrId    INT = (SELECT TOP 1 id FROM [Address] WHERE userId = @sellerId);

IF @sellerId IS NULL RAISERROR('Không tìm thấy seller@sellerhub.vn', 16, 1);
IF @buyerId  IS NULL RAISERROR('Không tìm thấy buyer@sellerhub.vn', 16, 1);

PRINT N'SellerId = ' + CAST(@sellerId AS NVARCHAR);
PRINT N'BuyerId  = ' + CAST(@buyerId  AS NVARCHAR);

-- ============================================================
-- BƯỚC 1: Thêm 20 sản phẩm BestOffer cho seller@sellerhub.vn
--         (nếu chưa có đủ 20 SP allowBestOffer = 1)
-- ============================================================
DECLARE @i INT = 1;
DECLARE @existing INT = (SELECT COUNT(*) FROM [Product]
                         WHERE sellerId = @sellerId AND allowBestOffer = 1);

PRINT N'Sản phẩm BestOffer hiện tại: ' + CAST(@existing AS NVARCHAR);

DECLARE @cat1 INT = (SELECT TOP 1 id FROM [Category] WHERE name = N'Điện thoại - Tablet');
DECLARE @cat2 INT = (SELECT TOP 1 id FROM [Category] WHERE name = N'Laptop - PC');
DECLARE @cat3 INT = (SELECT TOP 1 id FROM [Category] WHERE name = N'Thời trang - Phụ kiện');
IF @cat1 IS NULL SET @cat1 = 1;
IF @cat2 IS NULL SET @cat2 = 2;
IF @cat3 IS NULL SET @cat3 = 5;

DECLARE @prodTitles TABLE (n INT, t NVARCHAR(79), cat INT, price DECIMAL(10,2));
INSERT INTO @prodTitles VALUES
(1,  N'iPhone 15 Pro Max 256GB - Chính hãng VNA - Mới 100%',          @cat1, 29900000),
(2,  N'Samsung Galaxy S24 Ultra 512GB - Snapdragon 8 Gen 3',           @cat1, 32500000),
(3,  N'MacBook Pro M3 Pro 16inch 18GB/512GB - Space Black',            @cat2, 54900000),
(4,  N'Dell XPS 15 Core i9-13900H 32GB/1TB - OLED 3.5K',              @cat2, 46000000),
(5,  N'Xiaomi 14 Ultra - Leica Camera - 16GB/512GB',                   @cat1, 23500000),
(6,  N'iPad Pro M4 13inch WiFi 256GB - Nano-texture Glass',            @cat1, 36000000),
(7,  N'ASUS ZenBook Pro 14 OLED - Core i9 - RTX 4060',                @cat2, 42000000),
(8,  N'Sony WH-1000XM5 Wireless Headphone - Chống ồn ANC',            @cat3, 8500000),
(9,  N'Apple Watch Ultra 2 49mm - Titanium - GPS+Cellular',            @cat3, 22000000),
(10, N'Giày Nike Air Jordan 1 Retro High OG - Chicago Bulls',          @cat3, 5500000),
(11, N'Túi xách Louis Vuitton Neverfull MM - Monogram Canvas',         @cat3, 45000000),
(12, N'Đồng hồ Rolex Submariner Date 41mm - 126610LN',                 @cat3, 320000000),
(13, N'OnePlus 12 - Snapdragon 8 Gen 3 - 16GB/512GB - Silky Black',   @cat1, 17800000),
(14, N'Google Pixel 8 Pro 128GB - Bay chính hãng Mỹ',                  @cat1, 19500000),
(15, N'Lenovo ThinkPad X1 Carbon Gen 11 - Core i7-1365U - 32GB',      @cat2, 36500000),
(16, N'HP Spectre x360 14 - Core i7-1355U - 32GB/1TB - OLED',        @cat2, 39000000),
(17, N'Áo khoác Canada Goose Expedition Parka - Navy - Size M',        @cat3, 32000000),
(18, N'Kính Rayban Aviator Classic 58mm - Gold/G-15 Green Lens',       @cat3, 4800000),
(19, N'Samsung Galaxy Tab S9 Ultra - 14.6inch - WiFi - 256GB',        @cat1, 24500000),
(20, N'Surface Pro 10 - Core Ultra 7 - 16GB/512GB - Sapphire',        @cat2, 38000000);

WHILE @i <= 20
BEGIN
    DECLARE @t    NVARCHAR(79);
    DECLARE @cat  INT;
    DECLARE @pr   DECIMAL(10,2);
    SELECT @t = t, @cat = cat, @pr = price FROM @prodTitles WHERE n = @i;

    -- Chỉ insert nếu chưa có sản phẩm với title này của seller
    IF NOT EXISTS (SELECT 1 FROM [Product] WHERE sellerId = @sellerId AND title = @t)
    BEGIN
        INSERT INTO [Product]
            (title, description, price, images, categoryId, sellerId,
             isAuction, auctionEndTime, startPrice, reservePrice,
             allowBestOffer, minOfferPercent, autoAcceptPercent,
             condition, shippingType, shippingCost, returnPolicy,
             requireImmediatePayment, adRate, listingExpiresAt)
        VALUES (
            @t,
            N'Hàng chính hãng 100%. Bảo hành 12 tháng tại TTBH. Giao toàn quốc 1–3 ngày. '
            + N'Đóng gói cẩn thận, có hóa đơn VAT theo yêu cầu. '
            + N'Seller uy tín 5 năm kinh nghiệm. Liên hệ để được tư vấn.',
            @pr,
            NULL,
            @cat,
            @sellerId,
            0,       -- BuyItNow
            NULL,
            NULL,
            NULL,
            1,       -- allowBestOffer = true
            65 + (@i % 20),   -- minOfferPercent: 65–84%
            90 + (@i % 8),    -- autoAcceptPercent: 90–97%
            CASE (@i % 4) WHEN 0 THEN N'New' WHEN 1 THEN N'LikeNew'
                          WHEN 2 THEN N'VeryGood' ELSE N'New' END,
            CASE (@i % 3) WHEN 0 THEN N'FreeShipping'
                          WHEN 1 THEN N'FlatRate' ELSE N'FreeShipping' END,
            CASE (@i % 3) WHEN 1 THEN 35000 ELSE 0 END,
            CASE (@i % 2) WHEN 0 THEN N'Returns30Days' ELSE N'Returns60Days' END,
            1,       -- requireImmediatePayment
            CASE WHEN @i % 3 = 0 THEN CAST(@i AS DECIMAL(5,2)) ELSE 0 END,
            DATEADD(DAY, 30, GETDATE())
        );

        -- Tạo Inventory cho SP vừa tạo
        DECLARE @newPid INT = SCOPE_IDENTITY();
        INSERT INTO [Inventory] (productId, quantity, lastUpdated)
        VALUES (@newPid, 10 + @i, GETDATE());
    END
    SET @i = @i + 1;
END
PRINT N'✓ Đã đảm bảo 20 sản phẩm BestOffer cho seller@sellerhub.vn.';
GO

-- ============================================================
-- BƯỚC 2: Thêm BestOffer từ nhiều buyer cho các SP vừa tạo
-- ============================================================
DECLARE @sellerId  INT = (SELECT id FROM [User] WHERE email = N'seller@sellerhub.vn');
DECLARE @buyerId   INT = (SELECT id FROM [User] WHERE email = N'buyer@sellerhub.vn');
DECLARE @minBDemo  INT = (SELECT ISNULL(MIN(id), @buyerId) FROM [User] WHERE email LIKE N'buyer%@demo.vn');

-- Lấy tất cả SP allowBestOffer=1 của seller
DECLARE @boProdIds TABLE (rn INT IDENTITY(1,1), pid INT, pr DECIMAL(10,2));
INSERT INTO @boProdIds
    SELECT id, ISNULL(price, 1000000)
    FROM [Product]
    WHERE sellerId = @sellerId AND allowBestOffer = 1
    ORDER BY id;

DECLARE @prodCount INT = (SELECT COUNT(*) FROM @boProdIds);
PRINT N'Số SP BestOffer tìm thấy: ' + CAST(@prodCount AS NVARCHAR);

IF @prodCount = 0
BEGIN
    PRINT N'[WARN] Không có SP BestOffer nào, bỏ qua bước 2.';
    RETURN;
END

-- Danh sách buyers: gộp buyer gốc + buyer demo
DECLARE @buyers TABLE (rn INT IDENTITY(1,1), bid INT);
INSERT INTO @buyers VALUES (@buyerId);
INSERT INTO @buyers
    SELECT TOP 20 id FROM [User]
    WHERE email LIKE N'buyer%@demo.vn'
    ORDER BY id;
DECLARE @buyerCount INT = (SELECT COUNT(*) FROM @buyers);

-- Các loại trạng thái phân phối thực tế (nhiều Pending để demo)
DECLARE @statuses TABLE (n INT, s NVARCHAR(20));
INSERT INTO @statuses VALUES
(1, N'Pending'),  (2, N'Pending'),  (3, N'Pending'),  (4, N'Pending'),
(5, N'Accepted'), (6, N'Accepted'),
(7, N'Declined'),
(8, N'Countered'),(9, N'Countered'),
(10,N'Pending');

-- Ghi chú của buyer
DECLARE @buyerNotes TABLE (n INT, note NVARCHAR(300));
INSERT INTO @buyerNotes VALUES
(1,  N'Shop ơi mình muốn mua với giá này, có thể chấp nhận không ạ?'),
(2,  N'Giá này ok không shop? Mình sẽ mua ngay nếu được nhé.'),
(3,  N'Mình là khách quen của shop, shop ưu đãi thêm chút được không?'),
(4,  N'Mình mua cho người thân, budget chỉ có vậy thôi, shop cân nhắc giúp.'),
(5,  N'Hàng còn mới không shop? Giá này mình quyết định luôn.'),
(6,  N'Shop cho mình offer này, mình thanh toán ngay không cần chờ.'),
(7,  N'Mình so sánh nhiều nơi rồi, chỉ muốn mua của shop thôi, deal nhé?'),
(8,  N'Nếu được giá này mình sẽ giới thiệu thêm bạn bè mua shop.'),
(9,  N'Mình ở xa, ship thêm 1 chút nên muốn giảm giá bù lại, cảm ơn.'),
(10, N'First time mua hàng của shop, mong được ưu đãi nhé!');

DECLARE @i       INT = 1;
DECLARE @pid     INT;
DECLARE @pr      DECIMAL(10,2);
DECLARE @bid     INT;
DECLARE @stat    NVARCHAR(20);
DECLARE @note    NVARCHAR(300);
DECLARE @offAmt  DECIMAL(10,2);
DECLARE @cntAmt  DECIMAL(10,2);
DECLARE @repAt   DATETIME;

-- Mỗi sản phẩm sẽ có 5 offers từ 5 buyer khác nhau = 20 SP × 5 = 100 offers
DECLARE @j INT;
DECLARE @rn INT;

SET @i = 1;
WHILE @i <= @prodCount
BEGIN
    SELECT @pid = pid, @pr = pr FROM @boProdIds WHERE rn = @i;

    SET @j = 1;
    WHILE @j <= 5
    BEGIN
        SET @rn  = ((@j - 1) % @buyerCount) + 1;
        SELECT @bid = bid FROM @buyers WHERE rn = @rn;

        -- Bỏ qua nếu buyer chính là seller (self-offer)
        IF @bid = @sellerId
        BEGIN
            SET @j = @j + 1;
            CONTINUE;
        END

        SELECT @stat = s FROM @statuses WHERE n = ((@i * 3 + @j - 1) % 10) + 1;
        SELECT @note = note FROM @buyerNotes WHERE n = ((@j - 1) % 10) + 1;

        -- Giá offer: 70–90% giá niêm yết tùy vào j
        SET @offAmt = @pr * (0.70 + (@j - 1) * 0.05);

        -- Counter amount nếu status = Countered
        SET @cntAmt = CASE @stat WHEN N'Countered' THEN @pr * 0.88 ELSE NULL END;
        SET @repAt  = CASE @stat WHEN N'Pending'   THEN NULL
                                  ELSE DATEADD(HOUR, 2 + @j, DATEADD(DAY, -@i, GETDATE())) END;

        -- Chỉ insert nếu chưa có Pending offer của buyer này cho sản phẩm này
        IF NOT EXISTS (
            SELECT 1 FROM [BestOffer]
            WHERE productId = @pid AND buyerId = @bid AND status = N'Pending'
        )
        BEGIN
            INSERT INTO [BestOffer]
                (productId, buyerId, offerAmount, status,
                 counterAmount, buyerNote, sellerNote, createdAt, expiresAt, respondedAt)
            VALUES (
                @pid, @bid, @offAmt, @stat,
                @cntAmt,
                @note,
                CASE @stat
                    WHEN N'Accepted'  THEN N'Shop đồng ý! Bạn tiến hành đặt hàng nhé.'
                    WHEN N'Declined'  THEN N'Rất tiếc, giá bạn đề nghị thấp hơn mức shop có thể chấp nhận.'
                    WHEN N'Countered' THEN N'Shop đề nghị giá ' + CAST(CAST(@pr * 0.88 AS INT) AS NVARCHAR) + N' ₫, bạn có đồng ý không?'
                    ELSE NULL END,
                DATEADD(DAY, -@i, GETDATE()),
                DATEADD(HOUR, 48, DATEADD(DAY, -@i, GETDATE())),
                @repAt
            );
        END
        SET @j = @j + 1;
    END
    SET @i = @i + 1;
END

PRINT N'✓ Đã thêm offers cho tất cả SP BestOffer của seller@sellerhub.vn.';
GO

-- ============================================================
-- KIỂM TRA KẾT QUẢ
-- ============================================================
DECLARE @sellerId INT = (SELECT id FROM [User] WHERE email = N'seller@sellerhub.vn');

SELECT
    p.title          AS [Sản phẩm],
    p.price          AS [Giá niêm yết],
    COUNT(bo.id)     AS [Tổng offers],
    SUM(CASE bo.status WHEN N'Pending'   THEN 1 ELSE 0 END) AS [Pending],
    SUM(CASE bo.status WHEN N'Accepted'  THEN 1 ELSE 0 END) AS [Accepted],
    SUM(CASE bo.status WHEN N'Declined'  THEN 1 ELSE 0 END) AS [Declined],
    SUM(CASE bo.status WHEN N'Countered' THEN 1 ELSE 0 END) AS [Countered]
FROM [Product] p
LEFT JOIN [BestOffer] bo ON bo.productId = p.id
WHERE p.sellerId = @sellerId AND p.allowBestOffer = 1
GROUP BY p.id, p.title, p.price
ORDER BY COUNT(bo.id) DESC;

SELECT
    COUNT(*)                                            AS [Tổng BestOffer],
    SUM(CASE status WHEN N'Pending'   THEN 1 ELSE 0 END) AS [Pending],
    SUM(CASE status WHEN N'Accepted'  THEN 1 ELSE 0 END) AS [Accepted],
    SUM(CASE status WHEN N'Declined'  THEN 1 ELSE 0 END) AS [Declined],
    SUM(CASE status WHEN N'Countered' THEN 1 ELSE 0 END) AS [Countered]
FROM [BestOffer] bo
JOIN [Product] p ON p.id = bo.productId
WHERE p.sellerId = @sellerId;
GO

PRINT N'================================================================';
PRINT N'✅ Seed BestOffer demo hoàn thành!';
PRINT N'Vào /BestOffer/Index với tài khoản seller@sellerhub.vn để kiểm tra.';
PRINT N'================================================================';
GO
