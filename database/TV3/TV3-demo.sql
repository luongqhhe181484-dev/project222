-- Chỉ chạy trong bản sao demo.
IF DB_NAME() <> 'CloneEbayTV3Demo' THROW 51002,N'Hãy chọn CloneEbayTV3Demo.',1;
SET XACT_ABORT ON;
BEGIN TRAN;
DECLARE @email nvarchar(100)=N'tv3-demo@example.invalid', @seller int;
SELECT @seller=id FROM dbo.[User] WITH(UPDLOCK,HOLDLOCK) WHERE email=@email;
IF @seller IS NULL
BEGIN
    INSERT dbo.[User](username,email,role) VALUES(N'Shop demo TV3',@email,'VerifiedSeller');
    SET @seller=SCOPE_IDENTITY();
END;
INSERT dbo.Product(sellerId,title,price,isAuction)
SELECT @seller,v.title,v.price,0 FROM (VALUES (N'Sổ tay bìa vải',89000),(N'Bút máy',125000)) v(title,price)
WHERE NOT EXISTS(SELECT 1 FROM dbo.Product WHERE sellerId=@seller AND title=v.title);
INSERT dbo.Inventory(productId,quantity,lastUpdated)
SELECT id,5,GETUTCDATE() FROM dbo.Product p WHERE sellerId=@seller AND NOT EXISTS
(SELECT 1 FROM dbo.Inventory WHERE productId=p.id);
COMMIT;
