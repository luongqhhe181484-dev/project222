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
