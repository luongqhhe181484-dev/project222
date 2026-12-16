USE CloneEbayDB;
GO
SET NOCOUNT ON;
GO

PRINT N'================================================================';
PRINT N'SellerHub — SEED DỮ LIỆU LỚN (~500 dòng mỗi phần)';
PRINT N'Mật khẩu tất cả tài khoản mới: Password@123';
PRINT N'================================================================';
GO

-- ============================================================
-- SECTION 1: NGƯỜI DÙNG — 50 sellers + 50 buyers (100 tài khoản)
-- ============================================================
PRINT N'[1/9] Thêm 100 tài khoản...';
DECLARE @i   INT = 1;
DECLARE @pwd NVARCHAR(255) = N'AQAAAAIAAYagAAAAEOCy9ikJQgFhEm6Q9Y8ES3/49rPGDpBBsD5lLZ0K8xt/LaMx15R3HMyM3a5wUqWadw==';

WHILE @i <= 50
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [User] WHERE email = N'seller' + CAST(@i AS NVARCHAR) + N'@demo.vn')
        INSERT INTO [User] (username, email, password, role, avatarURL)
        VALUES (N'seller' + CAST(@i AS NVARCHAR),
                N'seller' + CAST(@i AS NVARCHAR) + N'@demo.vn',
                @pwd, N'VerifiedSeller', NULL);
    SET @i = @i + 1;
END

SET @i = 1;
WHILE @i <= 50
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [User] WHERE email = N'buyer' + CAST(@i AS NVARCHAR) + N'@demo.vn')
        INSERT INTO [User] (username, email, password, role, avatarURL)
        VALUES (N'buyer' + CAST(@i AS NVARCHAR),
                N'buyer' + CAST(@i AS NVARCHAR) + N'@demo.vn',
                @pwd, N'Buyer', NULL);
    SET @i = @i + 1;
END
PRINT N'[1] ✓ Đã thêm 100 tài khoản.';
GO

-- ============================================================
-- SECTION 2: ĐỊA CHỈ — 100 bản ghi (1 cho mỗi user mới)
-- ============================================================
PRINT N'[2/9] Thêm địa chỉ...';
DECLARE @i     INT;
DECLARE @uid   INT;
DECLARE @cn    INT;
DECLARE @city  NVARCHAR(50);
DECLARE @st    NVARCHAR(50);
DECLARE @minSId INT = (SELECT ISNULL(MIN(id), 1) FROM [User] WHERE email LIKE N'seller%@demo.vn');
DECLARE @minBId INT = (SELECT ISNULL(MIN(id), 2) FROM [User] WHERE email LIKE N'buyer%@demo.vn');

DECLARE @cities TABLE (n INT, city NVARCHAR(50), state NVARCHAR(50));
INSERT INTO @cities VALUES
(1,  N'Hà Nội',          N'Hà Nội'),
(2,  N'TP. Hồ Chí Minh', N'TP. Hồ Chí Minh'),
(3,  N'Đà Nẵng',         N'Đà Nẵng'),
(4,  N'Cần Thơ',         N'Cần Thơ'),
(5,  N'Hải Phòng',       N'Hải Phòng'),
(6,  N'Biên Hòa',        N'Đồng Nai'),
(7,  N'Nha Trang',       N'Khánh Hòa'),
(8,  N'Huế',             N'Thừa Thiên Huế'),
(9,  N'Vinh',            N'Nghệ An'),
(10, N'Vũng Tàu',        N'Bà Rịa - Vũng Tàu');

DECLARE @streets TABLE (n INT, s NVARCHAR(50));
INSERT INTO @streets VALUES
(1, N'Lê Lợi'),(2, N'Trần Hưng Đạo'),(3, N'Nguyễn Huệ'),(4, N'Lý Thái Tổ'),
(5, N'Đinh Tiên Hoàng'),(6, N'Hai Bà Trưng'),(7, N'Phan Đình Phùng'),
(8, N'Nguyễn Trãi'),(9, N'Trần Phú'),(10, N'Lê Duẩn');

SET @i = 1;
WHILE @i <= 50
BEGIN
    SET @uid = @minSId + @i - 1;
    SET @cn  = ((@i - 1) % 10) + 1;
    SELECT @city = city, @st = state FROM @cities WHERE n = @cn;
    DECLARE @str1 NVARCHAR(50);
    SELECT @str1 = s FROM @streets WHERE n = ((@i - 1) % 10) + 1;
    IF NOT EXISTS (SELECT 1 FROM [Address] WHERE userId = @uid)
        INSERT INTO [Address] (userId, fullName, phone, street, city, state, country, isDefault)
        VALUES (@uid, N'Người Bán ' + CAST(@i AS NVARCHAR),
                N'09' + RIGHT(N'00000000' + CAST(@i AS NVARCHAR), 8),
                CAST(@i AS NVARCHAR) + N' Đường ' + @str1,
                @city, @st, N'Việt Nam', 1);
    SET @i = @i + 1;
END

SET @i = 1;
WHILE @i <= 50
BEGIN
    SET @uid = @minBId + @i - 1;
    SET @cn  = ((@i - 1) % 10) + 1;
    SELECT @city = city, @st = state FROM @cities WHERE n = @cn;
    DECLARE @str2 NVARCHAR(50);
    SELECT @str2 = s FROM @streets WHERE n = ((@i * 3 - 1) % 10) + 1;
    IF NOT EXISTS (SELECT 1 FROM [Address] WHERE userId = @uid)
        INSERT INTO [Address] (userId, fullName, phone, street, city, state, country, isDefault)
        VALUES (@uid, N'Khách Hàng ' + CAST(@i AS NVARCHAR),
                N'03' + RIGHT(N'00000000' + CAST(@i * 3 AS NVARCHAR), 8),
                CAST(@i * 2 AS NVARCHAR) + N' Đường ' + @str2 + N', P.' + CAST(@cn AS NVARCHAR),
                @city, @st, N'Việt Nam', 1);
    SET @i = @i + 1;
END
PRINT N'[2] ✓ Đã thêm 100 địa chỉ.';
GO

-- ============================================================
-- SECTION 3: CỬA HÀNG (STORE) — 50 gian hàng
-- ============================================================
PRINT N'[3/9] Thêm 50 gian hàng...';
DECLARE @i    INT  = 1;
DECLARE @minSId INT = (SELECT ISNULL(MIN(id), 1) FROM [User] WHERE email LIKE N'seller%@demo.vn');

DECLARE @snames TABLE (n INT, nm NVARCHAR(60));
INSERT INTO @snames VALUES
(1,N'Tech Store Việt'),   (2,N'Điện Tử Hà Nội Official'),
(3,N'Fashion World VN'),  (4,N'Nhà Đẹp Shop'),
(5,N'Điện Lạnh Miền Nam'),(6,N'Phụ Kiện Xịn Store'),
(7,N'Hàng Hiệu Chính Hãng'),(8,N'Siêu Thị Mini Online'),
(9,N'Thể Thao Việt'),     (10,N'Mỹ Phẩm Nhật Bản');

WHILE @i <= 50
BEGIN
    DECLARE @sellerId INT  = @minSId + @i - 1;
    DECLARE @sn       INT  = ((@i - 1) % 10) + 1;
    DECLARE @snm      NVARCHAR(100);
    SELECT @snm = nm FROM @snames WHERE n = @sn;
    SET @snm = @snm + N' #' + CAST(@i AS NVARCHAR);
    IF NOT EXISTS (SELECT 1 FROM [Store] WHERE sellerId = @sellerId)
        INSERT INTO [Store] (sellerId, storeName, description, bannerImageURL)
        VALUES (@sellerId, @snm,
                N'Chào mừng đến với ' + @snm + N'. Cam kết hàng chính hãng, giao hàng toàn quốc, hỗ trợ đổi trả 30 ngày.',
                NULL);
    SET @i = @i + 1;
END
PRINT N'[3] ✓ Đã thêm 50 gian hàng.';
GO

-- ============================================================
-- SECTION 4: SẢN PHẨM — 500 sản phẩm (10 SP/seller)
-- ============================================================
PRINT N'[4/9] Thêm 500 sản phẩm...';
DECLARE @i        INT;
DECLARE @title    NVARCHAR(80);
DECLARE @price    DECIMAL(10,2);
DECLARE @catId    INT;
DECLARE @sId      INT;
DECLARE @isAuct   BIT;
DECLARE @allwBO   BIT;
DECLARE @cond     NVARCHAR(20);
DECLARE @ship     NVARCHAR(20);
DECLARE @shipc    DECIMAL(10,2);
DECLARE @retPol   NVARCHAR(20);
DECLARE @minSId   INT = (SELECT ISNULL(MIN(id), 1) FROM [User] WHERE email LIKE N'seller%@demo.vn');
DECLARE @tn       INT;

DECLARE @titles TABLE (n INT, t NVARCHAR(70), cat INT, basePrice DECIMAL(10,2));
INSERT INTO @titles VALUES
(1,  N'iPhone 15 Pro Max 256GB - Chính hãng VNA',         1, 29000000),
(2,  N'Samsung Galaxy S24 Ultra 512GB - New Seal',         1, 32000000),
(3,  N'Xiaomi 14 Ultra - Snapdragon 8 Gen 3 - 16GB RAM',  1, 22000000),
(4,  N'OPPO Find X7 Pro - Hasselblad Camera 50MP',        1, 20000000),
(5,  N'iPad Pro M4 11inch WiFi 256GB - Mới 100%',         1, 24000000),
(6,  N'Google Pixel 8 Pro 128GB - Chính hãng',            1, 18000000),
(7,  N'Vivo X100 Pro - Zeiss Camera - 12GB/256GB',        1, 16000000),
(8,  N'OnePlus 12 - Snapdragon 8 Gen 3 - 16GB/512GB',    1, 17000000),
(9,  N'Realme GT6 - Snapdragon 8s Gen 3 - 12GB/256GB',   1, 12000000),
(10, N'Nokia G42 5G - RAM 6GB - Pin 5000mAh',             1, 4500000),
(11, N'MacBook Pro M3 Pro 16inch - 18GB/512GB',           2, 52000000),
(12, N'MacBook Air M2 13inch - 8GB/256GB - Midnight',     2, 28000000),
(13, N'Dell XPS 15 9530 - Core i9-13900H - 32GB/1TB',    2, 45000000),
(14, N'HP Spectre x360 14 - Core i7-1355U - 32GB/1TB',   2, 38000000),
(15, N'Lenovo ThinkPad X1 Carbon Gen 11 - Core i7',       2, 35000000),
(16, N'ASUS ZenBook Pro 14 OLED - Core i9 - RTX 4060',   2, 40000000),
(17, N'MSI Creator Z16 HX Studio - i9/32GB/1TB',          2, 55000000),
(18, N'Surface Laptop 5 - Core i7 - 16GB/512GB',          2, 32000000),
(19, N'Acer Swift X 14 - AMD Ryzen 7 - 16GB/512GB',       2, 22000000),
(20, N'Razer Blade 14 - AMD Ryzen 9 - 16GB/1TB',          2, 48000000),
(21, N'Smart TV Samsung 65inch QLED 4K 2024',             3, 18000000),
(22, N'Tủ lạnh LG InverterLinear 2 cánh 500L',           3, 22000000),
(23, N'Máy giặt Panasonic 10kg Inverter NA-FD10X1',       3, 12000000),
(24, N'Điều hòa Daikin 12000 BTU Inverter FTKC35TVMV',   3, 14000000),
(25, N'Loa Bluetooth JBL Flip 6 - Chống nước IPX7',       3, 2500000),
(26, N'Máy hút bụi Dyson V15 Detect - Pin 60 phút',       3, 18000000),
(27, N'Lò vi sóng Samsung 23L Smart Inverter',            3, 3500000),
(28, N'Bình nước nóng Ariston 30L AN2 30 FE',            3, 2800000),
(29, N'Máy pha cà phê Nespresso Vertuo Next 1500W',       3, 4500000),
(30, N'Robot hút bụi iRobot Roomba j7+ - Tự đổ rác',     3, 15000000),
(31, N'Nồi chiên không dầu Philips 4.1L XXL - 2200W',    4, 2900000),
(32, N'Nồi áp suất điện Instant Pot Duo 7-in-1',         4, 2400000),
(33, N'Bếp từ đôi Bosch PUJ611BB1E - 2 vùng nấu',        4, 7500000),
(34, N'Máy lọc không khí Xiaomi Air Purifier 4 Pro',      4, 3200000),
(35, N'Máy xay sinh tố Blendjet 2 Portable - 800ml',      4, 1200000),
(36, N'Bàn ủi hơi nước Philips PerfectCare Elite',        4, 3800000),
(37, N'Máy lọc nước Kangaroo Hydrogen Plus - 9 cấp',      4, 6500000),
(38, N'Ghế công thái học Herman Miller Aeron - Size B',   4, 25000000),
(39, N'Đèn LED thông minh Philips Hue Starter Kit',       4, 2100000),
(40, N'Máy sấy quần áo Electrolux 8kg EDH803BEWA',       4, 11000000),
(41, N'Giày Nike Air Max 270 React - Nam/Nữ',             5, 2800000),
(42, N'Giày Adidas Ultra Boost 22 - Full Black',          5, 3200000),
(43, N'Túi xách da nữ Michael Kors Jet Set Medium',       5, 5500000),
(44, N'Đồng hồ Casio G-Shock GA-B2100-1A1 Solar',        5, 4200000),
(45, N'Kính mắt Rayban Aviator Classic RB3025 Gold',      5, 3800000),
(46, N'Áo khoác The North Face Nuptse 700 Fill - Unisex', 5, 7500000),
(47, N'Quần jean Levi''s 511 Slim Fit - Màu Stonewash',  5, 1800000),
(48, N'Mũ bucket Nike Heritage86 - Unisex',               5, 650000),
(49, N'Thắt lưng da bò Montblanc - Bản 3.5cm',           5, 3500000),
(50, N'Vòng tay Pandora Silver Moments - Size 17cm',      5, 2200000);

SET @i = 1;
WHILE @i <= 500
BEGIN
    SET @tn     = ((@i - 1) % 50) + 1;
    SELECT @title = t, @catId = cat, @price = basePrice FROM @titles WHERE n = @tn;
    SET @title  = LEFT(@title + N' #' + CAST(@i AS NVARCHAR), 80);
    SET @price  = @price * (0.80 + (@i % 25) * 0.01);    -- biến động ±20% giá
    SET @sId    = @minSId + ((@i - 1) % 50);              -- phân đều cho 50 sellers
    SET @isAuct = CASE WHEN @i % 7 = 0 THEN 1 ELSE 0 END;  -- ~71 SP đấu giá
    SET @allwBO = CASE WHEN @isAuct = 0 AND @i % 5 = 2 THEN 1 ELSE 0 END;  -- ~80 BestOffer
    SET @cond   = CASE (@i % 6) WHEN 0 THEN N'New'     WHEN 1 THEN N'LikeNew'
                                WHEN 2 THEN N'VeryGood' WHEN 3 THEN N'Good'
                                WHEN 4 THEN N'Acceptable' ELSE N'New' END;
    SET @ship   = CASE (@i % 3) WHEN 0 THEN N'FreeShipping'
                                WHEN 1 THEN N'FlatRate' ELSE N'LocalPickup' END;
    SET @shipc  = CASE @ship WHEN N'FlatRate' THEN 25000 + (@i % 6) * 10000 ELSE 0 END;
    SET @retPol = CASE (@i % 3) WHEN 0 THEN N'Returns30Days'
                                WHEN 1 THEN N'Returns60Days' ELSE N'NoReturns' END;

    INSERT INTO [Product]
        (title, description, price, images, categoryId, sellerId,
         isAuction, auctionEndTime, startPrice, reservePrice,
         allowBestOffer, minOfferPercent, autoAcceptPercent,
         condition, shippingType, shippingCost, returnPolicy,
         requireImmediatePayment, adRate, listingExpiresAt)
    VALUES (
        @title,
        N'Sản phẩm chất lượng cao, nguồn gốc rõ ràng. Bảo hành chính hãng 12 tháng. '
        + N'Giao hàng toàn quốc 2–4 ngày. Hỗ trợ đổi trả ' + @retPol + N'. Mã: SP-' + CAST(@i AS NVARCHAR),
        CASE @isAuct WHEN 0 THEN @price ELSE NULL END,
        NULL,
        @catId,
        @sId,
        @isAuct,
        CASE @isAuct WHEN 1 THEN DATEADD(DAY, 1 + (@i % 10), GETDATE()) ELSE NULL END,
        CASE @isAuct WHEN 1 THEN @price * 0.5 ELSE NULL END,
        CASE @isAuct WHEN 1 THEN @price * 0.9 ELSE NULL END,
        @allwBO,
        CASE @allwBO WHEN 1 THEN 60 + (@i % 20) ELSE NULL END,
        CASE @allwBO WHEN 1 THEN 85 + (@i % 10) ELSE NULL END,
        @cond, @ship, @shipc, @retPol,
        CASE @isAuct WHEN 0 THEN 1 ELSE 0 END,
        CASE WHEN @i % 4 = 0 THEN CAST((@i % 20) + 1 AS DECIMAL(5,2)) ELSE 0 END,
        CASE @isAuct WHEN 0 THEN DATEADD(DAY, 30, GETDATE()) ELSE NULL END
    );
    SET @i = @i + 1;
END
PRINT N'[4] ✓ Đã thêm 500 sản phẩm.';
GO

-- ============================================================
-- SECTION 5: TỒN KHO (INVENTORY) — 500 bản ghi
-- ============================================================
PRINT N'[5/9] Thêm 500 tồn kho...';
DECLARE @i    INT = 1;
DECLARE @minP INT = (SELECT MAX(id) - 499 FROM [Product]);
IF @minP < 1 SET @minP = 1;

WHILE @i <= 500
BEGIN
    DECLARE @pid1 INT = @minP + @i - 1;
    IF EXISTS (SELECT 1 FROM [Product] WHERE id = @pid1)
       AND NOT EXISTS (SELECT 1 FROM [Inventory] WHERE productId = @pid1)
        INSERT INTO [Inventory] (productId, quantity, lastUpdated)
        VALUES (@pid1,
                CASE WHEN @i % 20 = 0 THEN 0        -- hết hàng (tự động ẩn)
                     WHEN @i % 10 = 0 THEN 2         -- sắp hết
                     ELSE 10 + (@i % 90) END,
                DATEADD(HOUR, -(@i % 48), GETDATE()));
    SET @i = @i + 1;
END
PRINT N'[5] ✓ Đã thêm 500 bản ghi tồn kho.';
GO

-- ============================================================
-- SECTION 6: ĐƠN HÀNG (ORDER) — 500 đơn
-- ============================================================
PRINT N'[6/9] Thêm 500 đơn hàng...';
DECLARE @i     INT = 1;
DECLARE @bId   INT;
DECLARE @adId  INT;
DECLARE @ostat NVARCHAR(20);

DECLARE @buyerAddrs TABLE (rn INT IDENTITY(1,1), buid INT, adid INT);
INSERT INTO @buyerAddrs
    SELECT u.id, a.id
    FROM [User] u
    JOIN [Address] a ON a.userId = u.id AND a.isDefault = 1
    WHERE u.email LIKE N'buyer%@demo.vn'
    ORDER BY u.id;
DECLARE @baCount INT = (SELECT COUNT(*) FROM @buyerAddrs);
IF @baCount < 1 SET @baCount = 1;

DECLARE @statuses TABLE (n INT, s NVARCHAR(20));
INSERT INTO @statuses VALUES
(1,N'Delivered'),(2,N'Delivered'),(3,N'Delivered'),(4,N'Delivered'),
(5,N'Shipping'),(6,N'Shipping'),
(7,N'Confirmed'),(8,N'Pending'),
(9,N'Cancelled'),(10,N'Failed');

WHILE @i <= 500
BEGIN
    DECLARE @rn1 INT = ((@i - 1) % @baCount) + 1;
    SELECT @bId = buid, @adId = adid FROM @buyerAddrs WHERE rn = @rn1;
    SELECT @ostat = s FROM @statuses WHERE n = ((@i - 1) % 10) + 1;

    INSERT INTO [OrderTable] (buyerId, addressId, orderDate, totalPrice, status)
    VALUES (@bId, @adId,
            DATEADD(DAY, -(@i % 180), GETDATE()),
            500000 + (@i % 100) * 300000,
            @ostat);
    SET @i = @i + 1;
END
PRINT N'[6] ✓ Đã thêm 500 đơn hàng.';
GO

-- ============================================================
-- SECTION 7: CHI TIẾT ĐƠN HÀNG (ORDER ITEM) — 500 bản ghi
-- ============================================================
PRINT N'[7/9] Thêm 500 order items...';
DECLARE @i    INT = 1;
DECLARE @minO INT = (SELECT MAX(id) - 499 FROM [OrderTable]);
DECLARE @minP INT = (SELECT MAX(id) - 499 FROM [Product]);
IF @minO < 1 SET @minO = 1;
IF @minP < 1 SET @minP = 1;

WHILE @i <= 500
BEGIN
    DECLARE @oid  INT  = @minO + @i - 1;
    DECLARE @pid2 INT  = @minP + ((@i - 1) % 500);
    DECLARE @up   DECIMAL(10,2);

    SELECT @up = ISNULL(price, 500000) FROM [Product] WHERE id = @pid2;
    IF @up IS NULL OR @up = 0 SET @up = 500000;

    IF EXISTS (SELECT 1 FROM [OrderTable] WHERE id = @oid)
       AND EXISTS (SELECT 1 FROM [Product] WHERE id = @pid2)
       AND NOT EXISTS (SELECT 1 FROM [OrderItem] WHERE orderId = @oid AND productId = @pid2)
        INSERT INTO [OrderItem] (orderId, productId, quantity, unitPrice)
        VALUES (@oid, @pid2, 1 + (@i % 3), @up);
    SET @i = @i + 1;
END
PRINT N'[7] ✓ Đã thêm 500 order items.';
GO

-- ============================================================
-- SECTION 8: THANH TOÁN (PAYMENT) — 500 bản ghi
-- ============================================================
PRINT N'[8/9] Thêm 500 thanh toán...';
DECLARE @i    INT = 1;
DECLARE @minO INT = (SELECT MAX(id) - 499 FROM [OrderTable]);
IF @minO < 1 SET @minO = 1;

DECLARE @methods TABLE (n INT, m NVARCHAR(50));
INSERT INTO @methods VALUES (1,N'BankTransfer'),(2,N'VNPay'),(3,N'MoMo'),(4,N'COD'),(5,N'ZaloPay');

WHILE @i <= 500
BEGIN
    DECLARE @oid2 INT = @minO + @i - 1;
    DECLARE @bId2 INT;
    DECLARE @amt  DECIMAL(10,2);
    DECLARE @st2  NVARCHAR(20);
    DECLARE @meth NVARCHAR(50);
    DECLARE @pAt  DATETIME;

    SELECT @bId2 = buyerId, @amt = totalPrice, @st2 = status,
           @pAt  = DATEADD(HOUR, 1, orderDate)
    FROM [OrderTable] WHERE id = @oid2;

    SELECT @meth = m FROM @methods WHERE n = ((@i - 1) % 5) + 1;

    IF @bId2 IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [Payment] WHERE orderId = @oid2)
        INSERT INTO [Payment] (orderId, userId, amount, method, status, paidAt, releaseStatus, heldUntil, releasedAt)
        VALUES (@oid2, @bId2, @amt, @meth,
                CASE @st2 WHEN N'Delivered'      THEN N'Completed'
                           WHEN N'Cancelled'      THEN N'Refunded'
                           WHEN N'AwaitingPayment' THEN N'Pending'
                           ELSE N'Completed' END,
                @pAt,
                CASE @st2 WHEN N'Delivered' THEN N'Released'
                           WHEN N'Shipping'  THEN N'Held'
                           ELSE NULL END,
                CASE @st2 WHEN N'Shipping' THEN DATEADD(DAY, 10, @pAt) ELSE NULL END,
                CASE @st2 WHEN N'Delivered' THEN DATEADD(DAY, 3, @pAt) ELSE NULL END);
    SET @i = @i + 1;
END
PRINT N'[8] ✓ Đã thêm 500 bản ghi thanh toán.';
GO

-- ============================================================
-- SECTION 9: VẬN CHUYỂN (SHIPPING INFO) — ~350 bản ghi
-- ============================================================
PRINT N'[9/9] Thêm shipping info...';
DECLARE @i    INT = 1;
DECLARE @minO INT = (SELECT MAX(id) - 499 FROM [OrderTable]);
IF @minO < 1 SET @minO = 1;

DECLARE @carriers TABLE (n INT, c NVARCHAR(60));
INSERT INTO @carriers VALUES
(1,N'GHN - Giao Hàng Nhanh'),(2,N'GHTK - Giao Hàng Tiết Kiệm'),
(3,N'J&T Express'),           (4,N'Viettel Post'),
(5,N'VNPost - Bưu điện');

WHILE @i <= 500
BEGIN
    DECLARE @oid3   INT = @minO + @i - 1;
    DECLARE @ostat2 NVARCHAR(20);
    DECLARE @odate2 DATETIME;
    DECLARE @carr   NVARCHAR(60);
    DECLARE @sId2   INT;

    SELECT @ostat2 = status, @odate2 = orderDate FROM [OrderTable] WHERE id = @oid3;
    SELECT @carr = c FROM @carriers WHERE n = ((@i - 1) % 5) + 1;
    -- lấy sellerId từ sản phẩm trong đơn
    SELECT TOP 1 @sId2 = p.sellerId
    FROM [OrderItem] oi JOIN [Product] p ON p.id = oi.productId
    WHERE oi.orderId = @oid3;

    IF @ostat2 IN (N'Shipping', N'Delivered', N'Failed')
       AND NOT EXISTS (SELECT 1 FROM [ShippingInfo] WHERE orderId = @oid3 AND ISNULL(sellerId, 0) = ISNULL(@sId2, 0))
        INSERT INTO [ShippingInfo] (orderId, sellerId, carrier, trackingNumber, status, estimatedArrival,
                                    LabelRecipient, LabelPhone, ShippingFee)
        VALUES (@oid3, @sId2, @carr,
                N'VN' + CONVERT(NVARCHAR, @odate2, 12) + RIGHT(N'000000' + CAST(@oid3 AS NVARCHAR), 6),
                CASE @ostat2 WHEN N'Delivered' THEN N'Delivered'
                              WHEN N'Failed'    THEN N'Failed'
                              ELSE N'InTransit' END,
                DATEADD(DAY, 2 + (@i % 4), @odate2),
                N'Người nhận ' + CAST(@i AS NVARCHAR),
                N'09' + RIGHT(N'00000000' + CAST(@i * 7 AS NVARCHAR), 8),
                25000 + (@i % 6) * 10000);
    SET @i = @i + 1;
END
PRINT N'[9] ✓ Đã thêm shipping info.';
GO

-- ============================================================
-- SECTION 10: ĐÁNH GIÁ SẢN PHẨM (REVIEW) — 500 bản ghi
-- ============================================================
PRINT N'[10] Thêm 500 đánh giá...';
DECLARE @i    INT = 1;
DECLARE @minP INT = (SELECT MAX(id) - 499 FROM [Product]);
DECLARE @minB INT = (SELECT ISNULL(MIN(id), 2) FROM [User] WHERE email LIKE N'buyer%@demo.vn');
IF @minP < 1 SET @minP = 1;

DECLARE @comments TABLE (n INT, c NVARCHAR(250));
INSERT INTO @comments VALUES
(1,  N'Sản phẩm rất tốt, đúng mô tả, giao hàng nhanh. Sẽ ủng hộ shop tiếp!'),
(2,  N'Hàng chính hãng, đóng gói cẩn thận. Rất hài lòng với chất lượng sản phẩm.'),
(3,  N'Giao hàng đúng hẹn, sản phẩm hoạt động tốt. Cảm ơn shop nhiều!'),
(4,  N'Mua lần 2 rồi, không có gì chê. Giá tốt, hàng xịn. 5 sao!'),
(5,  N'Chất lượng tương xứng với giá tiền. Shop tư vấn nhiệt tình dễ chịu.'),
(6,  N'Sản phẩm đúng như hình, ship nhanh. Hài lòng lắm.'),
(7,  N'Hàng ok nhưng giao hơi chậm 1 ngày. Tuy nhiên sản phẩm tốt.'),
(8,  N'Tuyệt vời! Đây là lần thứ 3 mình mua tại shop này. Không thất vọng.'),
(9,  N'Sản phẩm hoàn hảo, bao bì đẹp, không bị móp hay trầy xước. 5 sao!'),
(10, N'Rất satisfied! Sẽ giới thiệu cho bạn bè mua tại đây.'),
(11, N'Có vài điểm chưa ưng nhưng nhìn chung ổn. Sẽ cân nhắc mua lại.'),
(12, N'Hàng bình thường, không có gì đặc biệt. Giá cả chấp nhận được.'),
(13, N'Giao hàng nhanh, nhân viên hỗ trợ tốt. Hài lòng với dịch vụ!'),
(14, N'Mua cho bé dùng, bé thích lắm. Chất lượng tốt, an toàn, bền.'),
(15, N'Sản phẩm đẹp hơn hình. Rất đáng tiền, mình rất hài lòng!');

DECLARE @replies TABLE (n INT, r NVARCHAR(200));
INSERT INTO @replies VALUES
(1, N'Cảm ơn bạn đã tin tưởng shop! Shop sẽ tiếp tục cải thiện dịch vụ.'),
(2, N'Dạ cảm ơn bạn đã để lại đánh giá tốt! Hẹn gặp lại bạn.'),
(3, N'Shop rất vui khi được bạn đánh giá cao! Chúc bạn sử dụng vui vẻ.'),
(4, N'Cảm ơn bạn nhiều! Shop xin lỗi vì giao hơi chậm, sẽ cố gắng hơn.'),
(5, N'Dạ cảm ơn bạn đã phản hồi. Chúc bạn hài lòng với sản phẩm nhé!');

WHILE @i <= 500
BEGIN
    DECLARE @pid3   INT = @minP + ((@i - 1) % 500);
    DECLARE @revId  INT = @minB + ((@i - 1) % 50);
    DECLARE @rating INT = CASE (@i % 10)
                              WHEN 0 THEN 5 WHEN 1 THEN 5 WHEN 2 THEN 5
                              WHEN 3 THEN 4 WHEN 4 THEN 4 WHEN 5 THEN 4
                              WHEN 6 THEN 3 WHEN 7 THEN 3
                              WHEN 8 THEN 2 ELSE 1 END;
    DECLARE @cmt  NVARCHAR(250);
    DECLARE @rep  NVARCHAR(200) = NULL;
    DECLARE @repAt DATETIME = NULL;
    SELECT @cmt = c FROM @comments WHERE n = ((@i - 1) % 15) + 1;
    IF @i % 3 = 0
    BEGIN
        SELECT @rep = r FROM @replies WHERE n = ((@i - 1) % 5) + 1;
        SET @repAt = DATEADD(DAY, -(@i % 90) + 2, GETDATE());
    END

    IF EXISTS (SELECT 1 FROM [Product] WHERE id = @pid3)
       AND NOT EXISTS (SELECT 1 FROM [Review] WHERE productId = @pid3 AND reviewerId = @revId)
        INSERT INTO [Review] (productId, reviewerId, rating, comment, createdAt, sellerReply, repliedAt)
        VALUES (@pid3, @revId, @rating, @cmt,
                DATEADD(DAY, -(@i % 90), GETDATE()), @rep, @repAt);
    SET @i = @i + 1;
END
PRINT N'[10] ✓ Đã thêm 500 đánh giá.';
GO

-- ============================================================
-- SECTION 11: GIÁ THẦU (BID) — 500 lượt đấu giá
-- ============================================================
PRINT N'[11] Thêm 500 bids...';
DECLARE @i     INT = 1;
DECLARE @minB  INT = (SELECT ISNULL(MIN(id), 2) FROM [User] WHERE email LIKE N'buyer%@demo.vn');

DECLARE @auctProds TABLE (rn INT IDENTITY(1,1), pid INT, sp DECIMAL(10,2));
INSERT INTO @auctProds
    SELECT id, ISNULL(startPrice, price * 0.5)
    FROM [Product] WHERE isAuction = 1 ORDER BY id;
DECLARE @aCount INT = (SELECT COUNT(*) FROM @auctProds);
IF @aCount < 1 SET @aCount = 1;

WHILE @i <= 500
BEGIN
    DECLARE @rn2  INT           = ((@i - 1) % @aCount) + 1;
    DECLARE @pid4 INT;
    DECLARE @sp2  DECIMAL(10,2);
    SELECT @pid4 = pid, @sp2 = sp FROM @auctProds WHERE rn = @rn2;
    IF @sp2 IS NULL SET @sp2 = 1000000;

    DECLARE @bidder INT = @minB + ((@i - 1) % 50);

    IF EXISTS (SELECT 1 FROM [Product] WHERE id = @pid4)
        INSERT INTO [Bid] (productId, bidderId, amount, bidTime, maxAmount)
        VALUES (@pid4, @bidder,
                @sp2 * (1 + (@i % 20) * 0.05),
                DATEADD(HOUR, -(@i % 72), GETDATE()),
                @sp2 * (1 + ((@i % 20) + 5) * 0.05));
    SET @i = @i + 1;
END
PRINT N'[11] ✓ Đã thêm 500 lượt đặt giá.';
GO

-- ============================================================
-- SECTION 12: BEST OFFER — 500 đề nghị trả giá
-- ============================================================
PRINT N'[12] Thêm 500 BestOffers...';
DECLARE @i    INT = 1;
DECLARE @minB INT = (SELECT ISNULL(MIN(id), 2) FROM [User] WHERE email LIKE N'buyer%@demo.vn');

DECLARE @boProds TABLE (rn INT IDENTITY(1,1), pid INT, pr DECIMAL(10,2));
INSERT INTO @boProds
    SELECT id, ISNULL(price, 1000000)
    FROM [Product] WHERE allowBestOffer = 1 ORDER BY id;
DECLARE @boCount INT = (SELECT COUNT(*) FROM @boProds);
IF @boCount < 1 SET @boCount = 1;

DECLARE @bostats TABLE (n INT, s NVARCHAR(20));
INSERT INTO @bostats VALUES (1,N'Pending'),(2,N'Accepted'),(3,N'Declined'),(4,N'Countered'),(5,N'Pending');

WHILE @i <= 500
BEGIN
    DECLARE @rn3   INT           = ((@i - 1) % @boCount) + 1;
    DECLARE @pid5  INT;
    DECLARE @pr3   DECIMAL(10,2);
    SELECT @pid5 = pid, @pr3 = pr FROM @boProds WHERE rn = @rn3;
    IF @pr3 IS NULL SET @pr3 = 1000000;

    DECLARE @boBuyer INT = @minB + ((@i - 1) % 50);
    DECLARE @boStat  NVARCHAR(20);
    SELECT @boStat = s FROM @bostats WHERE n = ((@i - 1) % 5) + 1;

    IF EXISTS (SELECT 1 FROM [Product] WHERE id = @pid5)
        INSERT INTO [BestOffer] (productId, buyerId, offerAmount, status,
                                 buyerNote, sellerNote, createdAt, expiresAt, respondedAt)
        VALUES (@pid5, @boBuyer,
                @pr3 * (0.70 + (@i % 25) * 0.01),
                @boStat,
                N'Mình muốn mua với giá này, shop xem xét giúp ạ!',
                CASE @boStat WHEN N'Accepted'   THEN N'Shop đồng ý, cảm ơn bạn!'
                              WHEN N'Declined'   THEN N'Giá bạn đề nghị thấp hơn mức shop có thể chấp nhận.'
                              WHEN N'Countered'  THEN N'Shop đề nghị giá khác, bạn xem xét nhé.'
                              ELSE NULL END,
                DATEADD(DAY, -(@i % 60), GETDATE()),
                DATEADD(DAY, -(@i % 60) + 3, GETDATE()),
                CASE @boStat WHEN N'Pending' THEN NULL
                              ELSE DATEADD(DAY, -(@i % 60) + 1, GETDATE()) END);
    SET @i = @i + 1;
END
PRINT N'[12] ✓ Đã thêm 500 BestOffers.';
GO

-- ============================================================
-- SECTION 13: MÃ GIẢM GIÁ (COUPON) — 100 mã
-- ============================================================
PRINT N'[13] Thêm 100 coupons...';
DECLARE @i    INT = 1;
DECLARE @minP INT = (SELECT MAX(id) - 499 FROM [Product]);
IF @minP < 1 SET @minP = 1;

WHILE @i <= 100
BEGIN
    DECLARE @code NVARCHAR(50) = N'DEAL' + CAST(@i AS NVARCHAR)
                                + CASE (@i % 5)
                                    WHEN 0 THEN N'FLASH'  WHEN 1 THEN N'SALE'
                                    WHEN 2 THEN N'VIP'    WHEN 3 THEN N'MEGA'
                                    ELSE N'HOT' END;
    DECLARE @disc DECIMAL(5,2) = 5.00 + (@i % 46);   -- 5–50%
    DECLARE @pid6 INT          = @minP + ((@i - 1) % 500);

    IF NOT EXISTS (SELECT 1 FROM [Coupon] WHERE code = @code)
        INSERT INTO [Coupon] (code, discountPercent, startDate, endDate, maxUsage, productId)
        VALUES (@code, @disc,
                DATEADD(DAY, -@i, GETDATE()),
                DATEADD(DAY, 30 + @i, GETDATE()),
                50 + (@i % 50),
                CASE WHEN @i % 3 = 0 THEN @pid6 ELSE NULL END);  -- 1/3 cho SP cụ thể
    SET @i = @i + 1;
END
PRINT N'[13] ✓ Đã thêm 100 mã giảm giá.';
GO

-- ============================================================
-- SECTION 14: KHIẾU NẠI (DISPUTE) — 50 bản ghi
-- ============================================================
PRINT N'[14] Thêm 50 disputes...';
DECLARE @i    INT = 1;
DECLARE @minO INT = (SELECT MAX(id) - 499 FROM [OrderTable]);
IF @minO < 1 SET @minO = 1;

DECLARE @dreasons TABLE (n INT, r NVARCHAR(300));
INSERT INTO @dreasons VALUES
(1, N'Sản phẩm không đúng mô tả — màu sắc và kích thước khác với ảnh đăng.'),
(2, N'Hàng bị hỏng khi nhận — đóng gói không đảm bảo an toàn.'),
(3, N'Nhận được hàng fake — không phải hàng chính hãng như cam kết.'),
(4, N'Giao sai sản phẩm — nhận được món khác với đơn đặt hàng.'),
(5, N'Sản phẩm thiếu phụ kiện — không đầy đủ như mô tả trên listing.');

DECLARE @dstats TABLE (n INT, s NVARCHAR(20));
INSERT INTO @dstats VALUES (1,N'Open'),(2,N'Open'),(3,N'Resolved'),(4,N'Closed'),(5,N'Open');

WHILE @i <= 50
BEGIN
    DECLARE @oid4  INT = @minO + ((@i - 1) % 500);
    DECLARE @bId3  INT;
    DECLARE @dreason NVARCHAR(300);
    DECLARE @dstat   NVARCHAR(20);
    SELECT @bId3 = buyerId FROM [OrderTable] WHERE id = @oid4;
    SELECT @dreason = r FROM @dreasons WHERE n = ((@i - 1) % 5) + 1;
    SELECT @dstat   = s FROM @dstats   WHERE n = ((@i - 1) % 5) + 1;

    IF @bId3 IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [Dispute] WHERE orderId = @oid4)
        INSERT INTO [Dispute] (orderId, raisedBy, description, status, resolution, createdAt)
        VALUES (@oid4, @bId3, @dreason, @dstat,
                CASE @dstat WHEN N'Resolved' THEN N'Seller đã đồng ý hoàn tiền 100% sau khi xem xét.'
                             WHEN N'Closed'   THEN N'Hai bên đã thỏa thuận và đồng ý kết thúc khiếu nại.'
                             ELSE NULL END,
                DATEADD(DAY, -(@i % 30), GETDATE()));
    SET @i = @i + 1;
END
PRINT N'[14] ✓ Đã thêm 50 khiếu nại.';
GO

-- ============================================================
-- SECTION 15: TIN NHẮN (MESSAGE) — 500 bản ghi
-- ============================================================
PRINT N'[15] Thêm 500 tin nhắn...';
DECLARE @i    INT = 1;
DECLARE @minS INT = (SELECT ISNULL(MIN(id), 1) FROM [User] WHERE email LIKE N'seller%@demo.vn');
DECLARE @minB INT = (SELECT ISNULL(MIN(id), 2) FROM [User] WHERE email LIKE N'buyer%@demo.vn');

DECLARE @msgs TABLE (n INT, m NVARCHAR(300));
INSERT INTO @msgs VALUES
(1,  N'Cho mình hỏi sản phẩm này còn hàng không ạ?'),
(2,  N'Dạ sản phẩm vẫn còn hàng, bạn có thể đặt ngay nhé!'),
(3,  N'Phí ship bao nhiêu vậy shop?'),
(4,  N'Freeship toàn quốc cho đơn từ 300k bạn nhé.'),
(5,  N'Shop có thể xuất hóa đơn VAT không ạ?'),
(6,  N'Dạ có, bạn ghi thông tin cần xuất hóa đơn trong ghi chú đơn hàng nhé.'),
(7,  N'Mình muốn mua số lượng lớn, có giá sỉ không?'),
(8,  N'Dạ có giá sỉ từ 10 cái trở lên, bạn nhắn số lượng để shop báo giá.'),
(9,  N'Sản phẩm bảo hành bao lâu ạ?'),
(10, N'Bảo hành 12 tháng chính hãng bạn nhé!'),
(11, N'Mình đặt hàng sáng nay, bao giờ giao ạ?'),
(12, N'Dự kiến 2–3 ngày làm việc sẽ đến bạn nhé. Shop sẽ cập nhật tracking.'),
(13, N'Có thể đổi màu khác không ạ?'),
(14, N'Dạ hiện tại chỉ còn màu đen và trắng thôi bạn ơi, sorry bạn.'),
(15, N'Cảm ơn shop đã tư vấn nhiệt tình ạ!'),
(16, N'Dạ cảm ơn bạn, chúc bạn mua sắm vui vẻ, mọi thắc mắc cứ nhắn shop nhé!'),
(17, N'Hàng của shop có phải chính hãng 100% không ạ?'),
(18, N'100% hàng chính hãng, có tem bảo hành đầy đủ, bạn yên tâm nhé.'),
(19, N'Mình ở Đà Nẵng thì mấy ngày nhận được ạ?'),
(20, N'1–2 ngày làm việc với Đà Nẵng qua GHN bạn nhé.');

WHILE @i <= 500
BEGIN
    DECLARE @sId3  INT = @minS + ((@i - 1) % 50);
    DECLARE @bId4  INT = @minB + ((@i - 1) % 50);
    DECLARE @msg   NVARCHAR(300);
    -- sender luân phiên: chẵn = buyer → seller, lẻ = seller → buyer
    DECLARE @sendId INT = CASE @i % 2 WHEN 0 THEN @bId4 ELSE @sId3 END;
    DECLARE @recvId INT = CASE @i % 2 WHEN 0 THEN @sId3 ELSE @bId4 END;
    SELECT @msg = m FROM @msgs WHERE n = ((@i - 1) % 20) + 1;

    INSERT INTO [Message] (senderId, receiverId, content, timestamp)
    VALUES (@sendId, @recvId, @msg,
            DATEADD(MINUTE, -(@i * 7 % 43200), GETDATE()));
    SET @i = @i + 1;
END
PRINT N'[15] ✓ Đã thêm 500 tin nhắn.';
GO

-- ============================================================
-- SECTION 16: PHẢN HỒI SELLER (FEEDBACK) — 50 bản ghi
-- ============================================================
PRINT N'[16] Thêm 50 seller feedbacks...';
DECLARE @i    INT = 1;
DECLARE @minS INT = (SELECT ISNULL(MIN(id), 1) FROM [User] WHERE email LIKE N'seller%@demo.vn');

WHILE @i <= 50
BEGIN
    DECLARE @sId4 INT  = @minS + @i - 1;
    DECLARE @rate DECIMAL(3,2) = 3.5 + (@i % 15) * 0.1;
    IF @rate > 5.0 SET @rate = 5.0;
    IF EXISTS (SELECT 1 FROM [User] WHERE id = @sId4)
       AND NOT EXISTS (SELECT 1 FROM [Feedback] WHERE sellerId = @sId4)
        INSERT INTO [Feedback] (sellerId, averageRating, totalReviews, positiveRate)
        VALUES (@sId4, @rate, 50 + @i * 2, 80.0 + (@i % 20));
    SET @i = @i + 1;
END
PRINT N'[16] ✓ Đã thêm 50 feedback seller.';
GO

-- ============================================================
-- SECTION 17: PHẢN HỒI HỆ THỐNG (SYSTEM FEEDBACK) — 50 bản ghi
-- ============================================================
PRINT N'[17] Thêm 50 system feedbacks...';
DECLARE @i    INT = 1;
DECLARE @minS INT = (SELECT ISNULL(MIN(id), 1) FROM [User] WHERE email LIKE N'seller%@demo.vn');

DECLARE @sfcats TABLE (n INT, cat NVARCHAR(50), ttl NVARCHAR(180));
INSERT INTO @sfcats VALUES
(1, N'UI/UX',        N'Giao diện Dashboard cần cải thiện thêm về responsive mobile'),
(2, N'Tính năng',    N'Mong muốn thêm tính năng thống kê doanh thu theo ngày và tuần'),
(3, N'Hiệu suất',    N'Trang danh sách sản phẩm load hơi chậm khi có nhiều ảnh'),
(4, N'Lỗi hệ thống', N'Thỉnh thoảng bị lỗi 500 khi upload nhiều ảnh cùng lúc'),
(5, N'Góp ý',        N'Nên thêm chức năng bulk edit để sửa nhiều sản phẩm cùng lúc');

WHILE @i <= 50
BEGIN
    DECLARE @sId5 INT = @minS + ((@i - 1) % 50);
    DECLARE @scat NVARCHAR(50);
    DECLARE @sttl NVARCHAR(200);
    SELECT @scat = cat, @sttl = ttl FROM @sfcats WHERE n = ((@i - 1) % 5) + 1;
    SET @sttl = LEFT(@sttl + N' (phản hồi #' + CAST(@i AS NVARCHAR) + N')', 200);

    IF EXISTS (SELECT 1 FROM [User] WHERE id = @sId5)
        INSERT INTO [SystemFeedback] (sellerId, title, category, content, status, createdAt)
        VALUES (@sId5, @sttl, @scat,
                N'Kính gửi team phát triển SellerHub, ' + @sttl
                + N'. Rất mong nhận được phản hồi và cải thiện sớm. Trân trọng!',
                CASE (@i % 3) WHEN 0 THEN N'Reviewed'
                               WHEN 1 THEN N'Submitted'
                               ELSE N'Closed' END,
                DATEADD(DAY, -@i, GETDATE()));
    SET @i = @i + 1;
END
PRINT N'[17] ✓ Đã thêm 50 system feedbacks.';
GO

-- ============================================================
-- SECTION 18: ORDER STATUS HISTORY — 500 bản ghi
-- ============================================================
PRINT N'[18] Thêm 500 order status history...';
DECLARE @i    INT = 1;
DECLARE @minO INT = (SELECT MAX(id) - 499 FROM [OrderTable]);
IF @minO < 1 SET @minO = 1;

DECLARE @transitions TABLE (n INT, f NVARCHAR(20), t NVARCHAR(20));
INSERT INTO @transitions VALUES
(1, N'AwaitingPayment', N'Pending'),
(2, N'Pending',         N'Confirmed'),
(3, N'Confirmed',       N'Shipping'),
(4, N'Shipping',        N'Delivered'),
(5, N'Pending',         N'Cancelled');

WHILE @i <= 500
BEGIN
    DECLARE @oid5  INT = @minO + @i - 1;
    DECLARE @sId6  INT;
    DECLARE @fromS NVARCHAR(20);
    DECLARE @toS   NVARCHAR(20);
    DECLARE @tn2   INT = ((@i - 1) % 5) + 1;
    SELECT @fromS = f, @toS = t FROM @transitions WHERE n = @tn2;

    SELECT TOP 1 @sId6 = p.sellerId
    FROM [OrderItem] oi JOIN [Product] p ON p.id = oi.productId
    WHERE oi.orderId = @oid5;

    IF @sId6 IS NOT NULL AND EXISTS (SELECT 1 FROM [OrderTable] WHERE id = @oid5)
        INSERT INTO [OrderStatusHistory] (OrderId, SellerId, FromStatus, ToStatus, Note, ChangedAt)
        VALUES (@oid5, @sId6, @fromS, @toS,
                CASE @toS WHEN N'Confirmed' THEN N'Seller đã xác nhận đơn hàng'
                           WHEN N'Shipping'  THEN N'Đơn hàng đã được giao cho đơn vị vận chuyển'
                           WHEN N'Delivered' THEN N'Giao hàng thành công'
                           WHEN N'Cancelled' THEN N'Đơn hàng đã bị hủy theo yêu cầu'
                           ELSE NULL END,
                DATEADD(HOUR, @i % 48, DATEADD(DAY, -(@i % 180), GETDATE())));
    SET @i = @i + 1;
END
PRINT N'[18] ✓ Đã thêm 500 order status history.';
GO

-- ============================================================
-- TỔNG KẾT
-- ============================================================
PRINT N'';
PRINT N'================================================================';
PRINT N'✅ HOÀN THÀNH SEED DỮ LIỆU LỚN!';
PRINT N'';
SELECT 'User'              AS [Bảng], COUNT(*) AS [Tổng dòng] FROM [User]
UNION ALL SELECT 'Address',          COUNT(*) FROM [Address]
UNION ALL SELECT 'Store',            COUNT(*) FROM [Store]
UNION ALL SELECT 'Product',          COUNT(*) FROM [Product]
UNION ALL SELECT 'Inventory',        COUNT(*) FROM [Inventory]
UNION ALL SELECT 'OrderTable',       COUNT(*) FROM [OrderTable]
UNION ALL SELECT 'OrderItem',        COUNT(*) FROM [OrderItem]
UNION ALL SELECT 'Payment',          COUNT(*) FROM [Payment]
UNION ALL SELECT 'ShippingInfo',     COUNT(*) FROM [ShippingInfo]
UNION ALL SELECT 'Review',           COUNT(*) FROM [Review]
UNION ALL SELECT 'Bid',              COUNT(*) FROM [Bid]
UNION ALL SELECT 'BestOffer',        COUNT(*) FROM [BestOffer]
UNION ALL SELECT 'Coupon',           COUNT(*) FROM [Coupon]
UNION ALL SELECT 'Dispute',          COUNT(*) FROM [Dispute]
UNION ALL SELECT 'Message',          COUNT(*) FROM [Message]
UNION ALL SELECT 'Feedback',         COUNT(*) FROM [Feedback]
UNION ALL SELECT 'SystemFeedback',   COUNT(*) FROM [SystemFeedback]
UNION ALL SELECT 'OrderStatusHistory',COUNT(*) FROM [OrderStatusHistory];
PRINT N'================================================================';
PRINT N'Mật khẩu tất cả tài khoản mới: Password@123';
PRINT N'================================================================';
GO
