-- Chạy sau schema gốc, trên database đang chọn trong SSMS.
SET XACT_ABORT ON;
BEGIN TRAN;
IF EXISTS (SELECT productId FROM dbo.Inventory WHERE productId IS NOT NULL GROUP BY productId HAVING COUNT(*) > 1)
    THROW 51001, N'Tồn tại nhiều dòng kho cho cùng sản phẩm. Đối soát trước khi cập nhật.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Inventory') AND name='UX_TV3_Stock')
    CREATE UNIQUE INDEX UX_TV3_Stock ON dbo.Inventory(productId) WHERE productId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Coupon') AND name='UX_TV3_Code')
    CREATE UNIQUE INDEX UX_TV3_Code ON dbo.Coupon(productId,code) WHERE productId IS NOT NULL AND code IS NOT NULL;
IF COL_LENGTH('dbo.Coupon','usedCount') IS NULL
    ALTER TABLE dbo.Coupon ADD usedCount int NOT NULL CONSTRAINT DF_TV3_Used DEFAULT 0;
IF OBJECT_ID('dbo.TV3Purchase','U') IS NULL
    CREATE TABLE dbo.TV3Purchase(
        requestId uniqueidentifier PRIMARY KEY, productId int NOT NULL,
        quantity int NOT NULL, code nvarchar(50) NULL, discountPercent decimal(5,2) NOT NULL);
COMMIT;
GO
CREATE OR ALTER PROCEDURE dbo.TV3SetStock
    @seller int, @product int, @expected int, @quantity int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    DECLARE @result varchar(20)='OK';
    IF NOT EXISTS(SELECT 1 FROM dbo.Product WITH (UPDLOCK,HOLDLOCK) WHERE id=@product AND sellerId=@seller)
        SET @result='NOT_OWNED';
    ELSE IF @quantity IS NULL OR @expected IS NULL OR @quantity<0
        SET @result='INVALID';
    ELSE IF EXISTS(SELECT 1 FROM dbo.Inventory WITH (UPDLOCK,HOLDLOCK) WHERE productId=@product)
    BEGIN
        UPDATE dbo.Inventory SET quantity=@quantity,lastUpdated=GETUTCDATE()
        WHERE productId=@product AND COALESCE(quantity,0)=@expected;
        IF @@ROWCOUNT=0 SET @result='STALE';
    END
    ELSE IF @expected=0
        INSERT dbo.Inventory(productId,quantity,lastUpdated) VALUES(@product,@quantity,GETUTCDATE());
    ELSE SET @result='STALE';
    COMMIT;
    SELECT @result AS Value;
END;
GO
CREATE OR ALTER PROCEDURE dbo.TV3PurchaseItem
    @request uniqueidentifier, @product int, @quantity int, @code nvarchar(50)=NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @code=NULLIF(UPPER(TRIM(@code)),N'');
    DECLARE @result varchar(30)='OK', @percent decimal(5,2)=0, @coupon int,
        @previous int, @oldQuantity int, @oldCode nvarchar(50), @stock int,
        @start datetime, @end datetime, @max int, @used int, @now datetime;
    BEGIN TRAN;
    SELECT @previous=productId,@oldQuantity=quantity,@oldCode=code,@percent=discountPercent
    FROM dbo.TV3Purchase WITH(UPDLOCK,HOLDLOCK) WHERE requestId=@request;
    IF @request IS NULL OR @quantity IS NULL OR @quantity<=0 OR @product IS NULL SET @result='INVALID';
    ELSE IF @previous IS NOT NULL
    BEGIN
        IF @previous<>@product OR @oldQuantity<>@quantity OR ISNULL(@oldCode,N'')<>ISNULL(@code,N'')
            SET @result='REQUEST_CONFLICT';
    END
    ELSE
    BEGIN
        SELECT @stock=quantity FROM dbo.Inventory WITH(UPDLOCK,HOLDLOCK) WHERE productId=@product;
        IF COALESCE(@stock,0)<@quantity SET @result='OUT_OF_STOCK';
        ELSE IF @code IS NOT NULL
        BEGIN
            SELECT @coupon=id,@percent=discountPercent,@start=startDate,@end=endDate,@max=maxUsage,@used=usedCount
            FROM dbo.Coupon WITH(UPDLOCK,HOLDLOCK) WHERE productId=@product AND code=@code;
            SET @now=GETUTCDATE();
            IF @coupon IS NULL SET @result='WRONG_PRODUCT_OR_CODE';
            ELSE IF @start IS NULL OR @end IS NULL OR @percent IS NULL OR @percent<=0 OR @percent>100 SET @result='INVALID_COUPON';
            ELSE IF @now<@start SET @result='NOT_STARTED';
            ELSE IF @now>=@end SET @result='EXPIRED';
            ELSE IF @max IS NULL OR @used>=@max SET @result='EXHAUSTED';
        END;
        IF @result='OK'
        BEGIN
            UPDATE dbo.Inventory SET quantity=quantity-@quantity,lastUpdated=GETUTCDATE() WHERE productId=@product;
            IF @coupon IS NOT NULL UPDATE dbo.Coupon SET usedCount=usedCount+1 WHERE id=@coupon;
            INSERT dbo.TV3Purchase(requestId,productId,quantity,code,discountPercent)
            VALUES(@request,@product,@quantity,@code,@percent);
        END;
    END;
    COMMIT;
    SELECT @result AS result, CASE WHEN @result='OK' THEN @percent ELSE 0 END AS discountPercent;
END;
GO
