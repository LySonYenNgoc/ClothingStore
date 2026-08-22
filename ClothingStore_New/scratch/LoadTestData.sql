-- =======================================================================================
-- Epic D.2.3 Load Testing Data Generation
-- Creates 100,000 Shipments, 100,000 ShipmentEvents, 100,000 WebhookAudits, 50,000 DeadLetters
-- =======================================================================================

SET NOCOUNT ON;

DECLARE @GHNProviderId INT;
SELECT @GHNProviderId = ShippingProviderId FROM ShippingProviders WHERE ProviderCode = 'GHN';
IF @GHNProviderId IS NULL
BEGIN
    INSERT INTO ShippingProviders (ProviderName, ProviderCode, IsActive) VALUES ('Giao Hàng Nhanh', 'GHN', 1);
    SET @GHNProviderId = SCOPE_IDENTITY();
END

-- 1. Create a dummy order to attach shipments to
DECLARE @DummyOrderId INT;
INSERT INTO Orders (OrderCode, CustomerId, OrderDate, TotalAmount, ShippingFee, FinalAmount, OrderStatus, ShippingRecipientName, ShippingPhone, ShippingAddress, ShippingWard, ShippingDistrict, ShippingProvince, PaymentMethod, PaymentStatus)
VALUES ('LOADTEST-001', NULL, GETUTCDATE(), 100000, 30000, 130000, 'ReadyToShip', 'Test', '0901234567', 'Test', 'Test', 'Test', 'Test', 'COD', 'Unpaid');
SET @DummyOrderId = SCOPE_IDENTITY();

-- 2. Generate 100,000 Shipments & Events
PRINT 'Generating 100,000 Shipments & Events...';
DECLARE @Batch INT = 1000;
DECLARE @TotalShipments INT = 100000;
DECLARE @i INT = 0;

WHILE @i < @TotalShipments
BEGIN
    BEGIN TRANSACTION;
    
    DECLARE @j INT = 0;
    WHILE @j < @Batch
    BEGIN
        DECLARE @TrackingCode NVARCHAR(50) = 'LT-' + CAST(NEWID() AS NVARCHAR(50));
        
        INSERT INTO Shipments (OrderId, ShippingProviderId, TrackingCode, ProviderReferenceId, Status, CreatedAt, UpdatedAt)
        VALUES (@DummyOrderId, @GHNProviderId, @TrackingCode, @TrackingCode, 'ReadyToPick', GETUTCDATE(), GETUTCDATE());
        
        DECLARE @ShipmentId INT = SCOPE_IDENTITY();
        
        INSERT INTO ShipmentEvents (ShipmentId, Status, ProviderStatus, Description, CreatedAt)
        VALUES (@ShipmentId, 'ReadyToPick', 'ready_to_pick', 'Load Test Data', GETUTCDATE());
        
        SET @j = @j + 1;
    END
    
    COMMIT TRANSACTION;
    SET @i = @i + @Batch;
    PRINT 'Inserted ' + CAST(@i AS NVARCHAR) + ' shipments...';
END

-- 3. Generate 100,000 WebhookAudits
PRINT 'Generating 100,000 WebhookAudits...';
SET @i = 0;
WHILE @i < 100000
BEGIN
    BEGIN TRANSACTION;
    SET @j = 0;
    WHILE @j < @Batch
    BEGIN
        INSERT INTO WebhookAudits (ProviderCode, Payload, Signature, IsSuccess, Status, CreatedAt, ProcessedAt)
        VALUES ('GHN', '{"load": "test"}', NEWID(), 1, 'Processed', GETUTCDATE(), GETUTCDATE());
        SET @j = @j + 1;
    END
    COMMIT TRANSACTION;
    SET @i = @i + @Batch;
    PRINT 'Inserted ' + CAST(@i AS NVARCHAR) + ' webhook audits...';
END

-- 4. Generate 50,000 WebhookDeadLetters
PRINT 'Generating 50,000 WebhookDeadLetters...';
SET @i = 0;
WHILE @i < 50000
BEGIN
    BEGIN TRANSACTION;
    SET @j = 0;
    WHILE @j < @Batch
    BEGIN
        INSERT INTO WebhookDeadLetters (ProviderCode, Payload, PayloadHash, ErrorMessage, RetryCount, IsResolved, IsPermanentFailure, CreatedAt)
        VALUES ('GHN', '{"load": "test"}', NEWID(), 'Load Test Failure', 0, 0, 0, GETUTCDATE());
        SET @j = @j + 1;
    END
    COMMIT TRANSACTION;
    SET @i = @i + @Batch;
    PRINT 'Inserted ' + CAST(@i AS NVARCHAR) + ' dead letters...';
END

PRINT 'DONE!';
