-- Áp dụng trong CSDL SellerHub hiện tại. Ứng dụng cũng chạy tập lệnh này khi khởi động.
IF OBJECT_ID(N'dbo.OrderTable', N'U') IS NULL OR OBJECT_ID(N'dbo.ShippingInfo', N'U') IS NULL
    THROW 50000, 'Select a SellerHub database before running this script.', 1;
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
IF COL_LENGTH(N'dbo.ShippingInfo', N'DeliveredAt') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [DeliveredAt] datetimeoffset NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'Route') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [Route] nvarchar(20) NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'LabelAddress') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [LabelAddress] nvarchar(500) NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'LabelRecipient') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [LabelRecipient] nvarchar(100) NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'LabelPhone') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [LabelPhone] nvarchar(20) NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'LocalPickup') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [LocalPickup] bit NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'PickupCode') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [PickupCode] nvarchar(6) NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'PickupAttempts') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [PickupAttempts] int NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'ShippingFee') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [ShippingFee] decimal(18,2) NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'ShippingDiscount') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [ShippingDiscount] decimal(18,2) NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'ReturnDays') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [ReturnDays] int NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'CancellationRequestedAt') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [CancellationRequestedAt] datetimeoffset NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'CancellationStatus') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [CancellationStatus] nvarchar(20) NULL;
IF COL_LENGTH(N'dbo.ShippingInfo', N'CancellationReason') IS NULL
    ALTER TABLE dbo.[ShippingInfo] ADD [CancellationReason] nvarchar(40) NULL;

IF COL_LENGTH(N'dbo.OrderStatusHistory', N'Description') IS NULL
    ALTER TABLE dbo.[OrderStatusHistory] ADD [Description] nvarchar(200) NULL;
IF COL_LENGTH(N'dbo.OrderStatusHistory', N'BuyerReadAt') IS NULL
    ALTER TABLE dbo.[OrderStatusHistory] ADD [BuyerReadAt] datetimeoffset NULL;

IF COL_LENGTH(N'dbo.ReturnRequest', N'SellerId') IS NULL
    ALTER TABLE dbo.[ReturnRequest] ADD [SellerId] int NULL REFERENCES dbo.[User](id);
IF COL_LENGTH(N'dbo.ReturnRequest', N'TrackingNumber') IS NULL
    ALTER TABLE dbo.[ReturnRequest] ADD [TrackingNumber] nvarchar(100) NULL;
IF COL_LENGTH(N'dbo.ReturnRequest', N'ReturnAddress') IS NULL
    ALTER TABLE dbo.[ReturnRequest] ADD [ReturnAddress] nvarchar(500) NULL;


-- Các cột của develop mà EF đọc khi nạp đơn từ CSDL main cũ.
IF COL_LENGTH(N'dbo.Payment', N'releaseStatus') IS NULL
    ALTER TABLE dbo.[Payment] ADD [releaseStatus] nvarchar(20) NULL;
IF COL_LENGTH(N'dbo.Payment', N'heldUntil') IS NULL
    ALTER TABLE dbo.[Payment] ADD [heldUntil] datetime NULL;
IF COL_LENGTH(N'dbo.Payment', N'releasedAt') IS NULL
    ALTER TABLE dbo.[Payment] ADD [releasedAt] datetime NULL;

IF COL_LENGTH(N'dbo.Product', N'startPrice') IS NULL
    ALTER TABLE dbo.[Product] ADD [startPrice] decimal(10,2) NULL;
IF COL_LENGTH(N'dbo.Product', N'reservePrice') IS NULL
    ALTER TABLE dbo.[Product] ADD [reservePrice] decimal(10,2) NULL;
IF COL_LENGTH(N'dbo.Product', N'allowBestOffer') IS NULL
    ALTER TABLE dbo.[Product] ADD [allowBestOffer] bit NULL;
IF COL_LENGTH(N'dbo.Product', N'minOfferPercent') IS NULL
    ALTER TABLE dbo.[Product] ADD [minOfferPercent] int NULL;
IF COL_LENGTH(N'dbo.Product', N'publishAt') IS NULL
    ALTER TABLE dbo.[Product] ADD [publishAt] datetime NULL;
IF COL_LENGTH(N'dbo.Product', N'condition') IS NULL
    ALTER TABLE dbo.[Product] ADD [condition] nvarchar(20) NULL;
IF COL_LENGTH(N'dbo.Product', N'auctionDurationDays') IS NULL
    ALTER TABLE dbo.[Product] ADD [auctionDurationDays] int NULL;
IF COL_LENGTH(N'dbo.Product', N'autoAcceptPercent') IS NULL
    ALTER TABLE dbo.[Product] ADD [autoAcceptPercent] int NULL;
IF COL_LENGTH(N'dbo.Product', N'returnPolicy') IS NULL
    ALTER TABLE dbo.[Product] ADD [returnPolicy] nvarchar(20) NULL;
IF COL_LENGTH(N'dbo.Product', N'shippingType') IS NULL
    ALTER TABLE dbo.[Product] ADD [shippingType] nvarchar(20) NULL;
IF COL_LENGTH(N'dbo.Product', N'shippingCost') IS NULL
    ALTER TABLE dbo.[Product] ADD [shippingCost] decimal(10,2) NULL;

-- TV2: 6 eBay business features (NV2/NV4/NV5) — 2026-12-15
IF COL_LENGTH(N'dbo.Product', N'adRate') IS NULL
    ALTER TABLE dbo.[Product] ADD [adRate] decimal(5,2) NULL;
IF COL_LENGTH(N'dbo.Product', N'requireImmediatePayment') IS NULL
    ALTER TABLE dbo.[Product] ADD [requireImmediatePayment] bit NULL;
IF COL_LENGTH(N'dbo.Product', N'listingExpiresAt') IS NULL
    ALTER TABLE dbo.[Product] ADD [listingExpiresAt] datetime NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Product') AND name = N'IX_Product_ListingExpiresAt')
    EXEC(N'CREATE INDEX IX_Product_ListingExpiresAt ON dbo.[Product]([listingExpiresAt]) WHERE [listingExpiresAt] IS NOT NULL');

COMMIT TRANSACTION;
