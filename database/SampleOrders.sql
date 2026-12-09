-- Local demonstration data. Run after the SellerHub accounts have been created.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @lockResult int;
EXEC @lockResult = sys.sp_getapplock @Resource = N'SellerHub.SampleOrders',
    @LockMode = 'Exclusive', @LockOwner = 'Transaction';
IF @lockResult < 0 THROW 50002, 'Could not lock sample orders.', 1;

DECLARE @seller int = (SELECT id FROM dbo.[User] WHERE email = N'seller@sellerhub.vn');
DECLARE @buyer int = (SELECT id FROM dbo.[User] WHERE email = N'buyer@sellerhub.vn');
IF @seller IS NULL OR @buyer IS NULL THROW 50003, 'Create the demo seller and buyer first.', 1;

DECLARE @secondSeller int = (SELECT id FROM dbo.[User] WHERE email = N'seller.hanoi@sellerhub.vn');
IF @secondSeller IS NULL
BEGIN
    INSERT dbo.[User](username, email, password, role) VALUES
        (N'sellerhanoi', N'seller.hanoi@sellerhub.vn',
         N'AQAAAAIAAYagAAAAEOCy9ikJQgFhEm6Q9Y8ES3/49rPGDpBBsD5lLZ0K8xt/LaMx15R3HMyM3a5wUqWadw==', N'VerifiedSeller');
    SET @secondSeller = CONVERT(int, SCOPE_IDENTITY());
    INSERT dbo.Store(sellerId, storeName) VALUES (@secondSeller, N'Văn phòng phẩm Hà Nội');
END;

DECLARE @street nvarchar(100) = N'28 Nguyễn Trãi, Thanh Xuân';
DECLARE @address int = (SELECT MIN(id) FROM dbo.Address WHERE userId = @buyer AND street = @street);
IF @address IS NULL
BEGIN
    INSERT dbo.Address(userId, fullName, phone, street, city, country, isDefault)
    VALUES (@buyer, N'Trần Minh Khách', N'0900000123', @street, N'Hà Nội', N'Việt Nam', 0);
    SET @address = CONVERT(int, SCOPE_IDENTITY());
END;

DECLARE @samples TABLE (slot int PRIMARY KEY, sellerId int, placed datetime, title nvarchar(255), price decimal(10,2), qty int);
INSERT @samples VALUES
    (1, @seller, '2026-12-04T08:15:00', N'Sổ tay bìa vải A5', 85000, 2),
    (2, @seller, '2026-12-04T09:30:00', N'Bút máy ngòi mảnh', 125000, 1),
    (3, @secondSeller, '2026-12-04T10:45:00', N'Hộp bút gỗ sồi', 99000, 1);

DECLARE @slot int = 1, @owner int, @placed datetime, @title nvarchar(255),
        @price decimal(10,2), @qty int, @product int, @order int;
WHILE @slot <= 3
BEGIN
    SELECT @owner = sellerId, @placed = placed, @title = title, @price = price, @qty = qty
    FROM @samples WHERE slot = @slot;
    IF NOT EXISTS (SELECT 1 FROM dbo.OrderTable WHERE buyerId = @buyer AND addressId = @address AND orderDate = @placed)
    BEGIN
        SELECT @product = MIN(id) FROM dbo.Product WHERE sellerId = @owner AND title = @title;
        IF @product IS NULL
        BEGIN
            INSERT dbo.Product(sellerId, title, price, isAuction) VALUES (@owner, @title, @price, 0);
            SET @product = CONVERT(int, SCOPE_IDENTITY());
        END;
        INSERT dbo.OrderTable(buyerId, addressId, orderDate, totalPrice, status)
        VALUES (@buyer, @address, @placed, @qty * @price, N'Pending');
        SET @order = CONVERT(int, SCOPE_IDENTITY());
        INSERT dbo.OrderItem(orderId, productId, quantity, unitPrice) VALUES (@order, @product, @qty, @price);
    END;
    SET @slot += 1;
END;
COMMIT TRANSACTION;
