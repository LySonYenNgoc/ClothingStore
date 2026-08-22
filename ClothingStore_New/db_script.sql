CREATE TABLE [CATEGORIES] (
    [CategoryID] int NOT NULL IDENTITY,
    [CategoryName] nvarchar(450) NOT NULL,
    [ParentCategoryID] int NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_CATEGORIES] PRIMARY KEY ([CategoryID]),
    CONSTRAINT [FK_CATEGORIES_CATEGORIES_ParentCategoryID] FOREIGN KEY ([ParentCategoryID]) REFERENCES [CATEGORIES] ([CategoryID])
);
GO


CREATE TABLE [COLORS] (
    [ColorID] int NOT NULL IDENTITY,
    [ColorName] nvarchar(max) NOT NULL,
    [HexCode] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_COLORS] PRIMARY KEY ([ColorID])
);
GO


CREATE TABLE [COUPONS] (
    [CouponID] int NOT NULL IDENTITY,
    [CouponCode] nvarchar(max) NOT NULL,
    [DiscountType] nvarchar(max) NOT NULL,
    [DiscountValue] numeric(18,2) NOT NULL,
    [MinOrderValue] numeric(18,2) NOT NULL,
    [UsageLimit] int NULL,
    [UsedCount] int NOT NULL,
    [ValidFrom] datetime2 NOT NULL,
    [ValidTo] datetime2 NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NULL,
    [UpdatedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_COUPONS] PRIMARY KEY ([CouponID])
);
GO


CREATE TABLE [DISCOUNTPROGRAMS] (
    [ProgramID] int NOT NULL IDENTITY,
    [ProgramName] nvarchar(max) NOT NULL,
    [DiscountPercent] int NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NULL,
    [UpdatedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_DISCOUNTPROGRAMS] PRIMARY KEY ([ProgramID])
);
GO


CREATE TABLE [INVENTORY_RESERVATIONS] (
    [ReservationId] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [VariantId] int NOT NULL,
    [Quantity] int NOT NULL,
    [ExpiredAt] datetime2 NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [Status] nvarchar(max) NOT NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_INVENTORY_RESERVATIONS] PRIMARY KEY ([ReservationId])
);
GO


CREATE TABLE [MEMBERSHIPS] (
    [MembershipID] int NOT NULL IDENTITY,
    [MembershipName] nvarchar(max) NOT NULL,
    [MinPoint] int NOT NULL,
    [MaxPoint] int NULL,
    [DiscountPercent] numeric(5,2) NOT NULL,
    CONSTRAINT [PK_MEMBERSHIPS] PRIMARY KEY ([MembershipID])
);
GO


CREATE TABLE [ProcessedWebhooks] (
    [Id] int NOT NULL IDENTITY,
    [Provider] nvarchar(450) NOT NULL,
    [WebhookId] nvarchar(450) NOT NULL,
    [TrackingCode] nvarchar(max) NOT NULL,
    [PayloadHash] nvarchar(max) NOT NULL,
    [EventId] nvarchar(max) NULL,
    [ReceivedAt] datetime2 NOT NULL,
    [ProcessedAt] datetime2 NULL,
    CONSTRAINT [PK_ProcessedWebhooks] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [PROVINCES] (
    [ProvinceId] int NOT NULL,
    [Code] nvarchar(20) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_PROVINCES] PRIMARY KEY ([ProvinceId])
);
GO


CREATE TABLE [ROLES] (
    [RoleId] int NOT NULL IDENTITY,
    [Name] nvarchar(max) NOT NULL,
    [NormalizedName] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_ROLES] PRIMARY KEY ([RoleId])
);
GO


CREATE TABLE [SEARCHLOGS] (
    [SearchLogId] int NOT NULL IDENTITY,
    [Keyword] nvarchar(255) NOT NULL,
    [NormalizedKeyword] nvarchar(255) NOT NULL,
    [CustomerId] int NULL,
    [IpAddress] nvarchar(50) NULL,
    [ResultCount] int NOT NULL,
    [ElapsedMilliseconds] bigint NOT NULL,
    [SearchedAt] datetime2 NOT NULL,
    [ClickedProductId] int NULL,
    [ClickedAt] datetime2 NULL,
    CONSTRAINT [PK_SEARCHLOGS] PRIMARY KEY ([SearchLogId])
);
GO


CREATE TABLE [ShipmentOutboxes] (
    [Id] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [ShipmentId] int NOT NULL,
    [Provider] nvarchar(max) NOT NULL,
    [Payload] nvarchar(max) NOT NULL,
    [Status] nvarchar(max) NOT NULL,
    [RetryCount] int NOT NULL,
    [LastAttemptAt] datetime2 NULL,
    [NextAttemptAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ProcessedAt] datetime2 NULL,
    [Error] nvarchar(max) NULL,
    CONSTRAINT [PK_ShipmentOutboxes] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [SHIPPINGPROVIDERS] (
    [ShippingProviderId] int NOT NULL IDENTITY,
    [ProviderCode] nvarchar(max) NOT NULL,
    [ProviderName] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_SHIPPINGPROVIDERS] PRIMARY KEY ([ShippingProviderId])
);
GO


CREATE TABLE [ShippingZones] (
    [ShippingZoneId] int NOT NULL IDENTITY,
    [ZoneCode] nvarchar(max) NOT NULL,
    [ZoneName] nvarchar(max) NOT NULL,
    [BaseFee] numeric(18,2) NOT NULL,
    [FeePerKg] numeric(18,2) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_ShippingZones] PRIMARY KEY ([ShippingZoneId])
);
GO


CREATE TABLE [SIZES] (
    [SizeID] int NOT NULL IDENTITY,
    [SizeCode] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    [SortOrder] int NOT NULL,
    CONSTRAINT [PK_SIZES] PRIMARY KEY ([SizeID])
);
GO


CREATE TABLE [SUPPLIERS] (
    [SupplierID] int NOT NULL IDENTITY,
    [SupplierName] nvarchar(max) NOT NULL,
    [ContactPerson] nvarchar(max) NOT NULL,
    [Email] nvarchar(max) NOT NULL,
    [Phone] nvarchar(max) NOT NULL,
    [Address] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_SUPPLIERS] PRIMARY KEY ([SupplierID])
);
GO


CREATE TABLE [SystemAlerts] (
    [AlertId] int NOT NULL IDENTITY,
    [Severity] nvarchar(max) NOT NULL,
    [Title] nvarchar(max) NOT NULL,
    [Message] nvarchar(max) NOT NULL,
    [IsRead] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_SystemAlerts] PRIMARY KEY ([AlertId])
);
GO


CREATE TABLE [SystemAuditLogs] (
    [Id] int NOT NULL IDENTITY,
    [Action] nvarchar(450) NOT NULL,
    [TargetId] nvarchar(max) NOT NULL,
    [AdminUsername] nvarchar(max) NULL,
    [AdminId] int NULL,
    [Details] nvarchar(max) NULL,
    [IpAddress] nvarchar(max) NULL,
    [UserAgent] nvarchar(max) NULL,
    [IsSuccess] bit NOT NULL,
    [ErrorMessage] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_SystemAuditLogs] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [SYSTEMSETTINGS] (
    [Key] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NOT NULL,
    [Description] nvarchar(max) NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_SYSTEMSETTINGS] PRIMARY KEY ([Key])
);
GO


CREATE TABLE [WEBHOOKAUDITS] (
    [AuditId] int NOT NULL IDENTITY,
    [ProviderCode] nvarchar(450) NOT NULL,
    [Payload] nvarchar(max) NOT NULL,
    [Signature] nvarchar(450) NULL,
    [Status] nvarchar(max) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ProcessedAt] datetime2 NULL,
    [IsSuccess] bit NOT NULL,
    [ErrorMessage] nvarchar(max) NULL,
    CONSTRAINT [PK_WEBHOOKAUDITS] PRIMARY KEY ([AuditId])
);
GO


CREATE TABLE [WebhookDeadLetters] (
    [DeadLetterId] int NOT NULL IDENTITY,
    [ProviderCode] nvarchar(max) NOT NULL,
    [Payload] nvarchar(max) NOT NULL,
    [PayloadHash] nvarchar(450) NOT NULL,
    [ErrorMessage] nvarchar(max) NULL,
    [RetryCount] int NOT NULL,
    [IsResolved] bit NOT NULL,
    [IsPermanentFailure] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ResolvedAt] datetime2 NULL,
    CONSTRAINT [PK_WebhookDeadLetters] PRIMARY KEY ([DeadLetterId])
);
GO


CREATE TABLE [PRODUCTS] (
    [ProductID] int NOT NULL IDENTITY,
    [ProductName] nvarchar(max) NOT NULL,
    [SearchNormalizedName] nvarchar(500) NULL,
    [Slug] nvarchar(450) NOT NULL,
    [ThumbnailUrl] nvarchar(max) NULL,
    [Description] nvarchar(max) NULL,
    [Gender] nvarchar(max) NOT NULL,
    [Material] nvarchar(max) NOT NULL,
    [FitType] nvarchar(max) NOT NULL,
    [CareInstructions] nvarchar(max) NOT NULL,
    [CategoryID] int NOT NULL,
    [ProgramID] int NULL,
    [IsActive] bit NOT NULL,
    [IsBestSeller] bit NOT NULL,
    [CreatedAt] datetime2 NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_PRODUCTS] PRIMARY KEY ([ProductID]),
    CONSTRAINT [FK_PRODUCTS_CATEGORIES_CategoryID] FOREIGN KEY ([CategoryID]) REFERENCES [CATEGORIES] ([CategoryID]) ON DELETE CASCADE,
    CONSTRAINT [FK_PRODUCTS_DISCOUNTPROGRAMS_ProgramID] FOREIGN KEY ([ProgramID]) REFERENCES [DISCOUNTPROGRAMS] ([ProgramID])
);
GO


CREATE TABLE [CUSTOMERS] (
    [CustomerId] int NOT NULL IDENTITY,
    [FullName] nvarchar(max) NOT NULL,
    [Phone] nvarchar(max) NOT NULL,
    [Email] nvarchar(max) NULL,
    [RewardPoints] int NOT NULL,
    [TotalOrders] int NOT NULL,
    [MembershipID] int NOT NULL,
    [CreatedAt] datetime2 NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_CUSTOMERS] PRIMARY KEY ([CustomerId]),
    CONSTRAINT [FK_CUSTOMERS_MEMBERSHIPS_MembershipID] FOREIGN KEY ([MembershipID]) REFERENCES [MEMBERSHIPS] ([MembershipID]) ON DELETE CASCADE
);
GO


CREATE TABLE [DISTRICTS] (
    [DistrictId] int NOT NULL,
    [ProvinceId] int NOT NULL,
    [Code] nvarchar(20) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_DISTRICTS] PRIMARY KEY ([DistrictId]),
    CONSTRAINT [FK_DISTRICTS_PROVINCES_ProvinceId] FOREIGN KEY ([ProvinceId]) REFERENCES [PROVINCES] ([ProvinceId]) ON DELETE CASCADE
);
GO


CREATE TABLE [ShippingZoneProvinces] (
    [Id] int NOT NULL IDENTITY,
    [ShippingZoneId] int NOT NULL,
    [ProvinceId] int NOT NULL,
    CONSTRAINT [PK_ShippingZoneProvinces] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ShippingZoneProvinces_PROVINCES_ProvinceId] FOREIGN KEY ([ProvinceId]) REFERENCES [PROVINCES] ([ProvinceId]) ON DELETE CASCADE,
    CONSTRAINT [FK_ShippingZoneProvinces_ShippingZones_ShippingZoneId] FOREIGN KEY ([ShippingZoneId]) REFERENCES [ShippingZones] ([ShippingZoneId]) ON DELETE CASCADE
);
GO


CREATE TABLE [GOODSRECEIPTS] (
    [ReceiptID] int NOT NULL IDENTITY,
    [ReceiptDate] datetime2 NOT NULL,
    [TotalCost] numeric(18,2) NOT NULL,
    [SupplierID] int NOT NULL,
    CONSTRAINT [PK_GOODSRECEIPTS] PRIMARY KEY ([ReceiptID]),
    CONSTRAINT [FK_GOODSRECEIPTS_SUPPLIERS_SupplierID] FOREIGN KEY ([SupplierID]) REFERENCES [SUPPLIERS] ([SupplierID]) ON DELETE CASCADE
);
GO


CREATE TABLE [PRODUCTRELATIONSHIPS] (
    [ProductID] int NOT NULL,
    [LinkedProductID] int NOT NULL,
    CONSTRAINT [PK_PRODUCTRELATIONSHIPS] PRIMARY KEY ([ProductID], [LinkedProductID]),
    CONSTRAINT [FK_PRODUCTRELATIONSHIPS_PRODUCTS_LinkedProductID] FOREIGN KEY ([LinkedProductID]) REFERENCES [PRODUCTS] ([ProductID]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PRODUCTRELATIONSHIPS_PRODUCTS_ProductID] FOREIGN KEY ([ProductID]) REFERENCES [PRODUCTS] ([ProductID]) ON DELETE CASCADE
);
GO


CREATE TABLE [PRODUCTVARIANTS] (
    [VariantID] int NOT NULL IDENTITY,
    [SKU] nvarchar(450) NOT NULL,
    [SellingPrice] numeric(18,2) NOT NULL,
    [PhysicalStock] int NOT NULL,
    [ReservedStock] int NOT NULL,
    [ProductID] int NOT NULL,
    [SizeID] int NOT NULL,
    [ColorID] int NOT NULL,
    [WeightInGrams] int NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NULL,
    [UpdatedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_PRODUCTVARIANTS] PRIMARY KEY ([VariantID]),
    CONSTRAINT [FK_PRODUCTVARIANTS_COLORS_ColorID] FOREIGN KEY ([ColorID]) REFERENCES [COLORS] ([ColorID]) ON DELETE CASCADE,
    CONSTRAINT [FK_PRODUCTVARIANTS_PRODUCTS_ProductID] FOREIGN KEY ([ProductID]) REFERENCES [PRODUCTS] ([ProductID]) ON DELETE CASCADE,
    CONSTRAINT [FK_PRODUCTVARIANTS_SIZES_SizeID] FOREIGN KEY ([SizeID]) REFERENCES [SIZES] ([SizeID]) ON DELETE CASCADE
);
GO


CREATE TABLE [ACCOUNTS] (
    [UserId] int NOT NULL IDENTITY,
    [UserName] nvarchar(max) NOT NULL,
    [Email] nvarchar(450) NOT NULL,
    [PasswordHash] nvarchar(max) NOT NULL,
    [Status] nvarchar(max) NOT NULL,
    [CustomerId] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [LastLoginAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_ACCOUNTS] PRIMARY KEY ([UserId]),
    CONSTRAINT [FK_ACCOUNTS_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([CustomerId])
);
GO


CREATE TABLE [CARTS] (
    [CartID] int NOT NULL IDENTITY,
    [Status] nvarchar(max) NOT NULL,
    [SessionKey] nvarchar(450) NULL,
    [CreatedAt] datetime2 NULL,
    [UpdatedAt] datetime2 NULL,
    [CustomerId] int NULL,
    CONSTRAINT [PK_CARTS] PRIMARY KEY ([CartID]),
    CONSTRAINT [FK_CARTS_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([CustomerId])
);
GO


CREATE TABLE [ShippingZoneDistricts] (
    [Id] int NOT NULL IDENTITY,
    [ShippingZoneId] int NOT NULL,
    [DistrictId] int NOT NULL,
    CONSTRAINT [PK_ShippingZoneDistricts] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ShippingZoneDistricts_DISTRICTS_DistrictId] FOREIGN KEY ([DistrictId]) REFERENCES [DISTRICTS] ([DistrictId]) ON DELETE CASCADE,
    CONSTRAINT [FK_ShippingZoneDistricts_ShippingZones_ShippingZoneId] FOREIGN KEY ([ShippingZoneId]) REFERENCES [ShippingZones] ([ShippingZoneId]) ON DELETE CASCADE
);
GO


CREATE TABLE [WARDS] (
    [WardId] int NOT NULL,
    [DistrictId] int NOT NULL,
    [Code] nvarchar(20) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_WARDS] PRIMARY KEY ([WardId]),
    CONSTRAINT [FK_WARDS_DISTRICTS_DistrictId] FOREIGN KEY ([DistrictId]) REFERENCES [DISTRICTS] ([DistrictId]) ON DELETE CASCADE
);
GO


CREATE TABLE [GOODSRECEIPTDETAILS] (
    [ReceiptDetailID] int NOT NULL IDENTITY,
    [Quantity] int NOT NULL,
    [ImportPrice] numeric(18,2) NOT NULL,
    [ReceiptID] int NOT NULL,
    [VariantID] int NOT NULL,
    CONSTRAINT [PK_GOODSRECEIPTDETAILS] PRIMARY KEY ([ReceiptDetailID]),
    CONSTRAINT [FK_GOODSRECEIPTDETAILS_GOODSRECEIPTS_ReceiptID] FOREIGN KEY ([ReceiptID]) REFERENCES [GOODSRECEIPTS] ([ReceiptID]) ON DELETE CASCADE,
    CONSTRAINT [FK_GOODSRECEIPTDETAILS_PRODUCTVARIANTS_VariantID] FOREIGN KEY ([VariantID]) REFERENCES [PRODUCTVARIANTS] ([VariantID]) ON DELETE CASCADE
);
GO


CREATE TABLE [PRODUCTIMAGES] (
    [ImageID] int NOT NULL IDENTITY,
    [DisplayOrder] int NOT NULL,
    [ImageURL] nvarchar(max) NOT NULL,
    [VariantID] int NOT NULL,
    [IsMain] bit NOT NULL,
    CONSTRAINT [PK_PRODUCTIMAGES] PRIMARY KEY ([ImageID]),
    CONSTRAINT [FK_PRODUCTIMAGES_PRODUCTVARIANTS_VariantID] FOREIGN KEY ([VariantID]) REFERENCES [PRODUCTVARIANTS] ([VariantID]) ON DELETE CASCADE
);
GO


CREATE TABLE [ACCOUNTROLES] (
    [UserId] int NOT NULL,
    [RoleId] int NOT NULL,
    CONSTRAINT [PK_ACCOUNTROLES] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_ACCOUNTROLES_ACCOUNTS_UserId] FOREIGN KEY ([UserId]) REFERENCES [ACCOUNTS] ([UserId]) ON DELETE CASCADE,
    CONSTRAINT [FK_ACCOUNTROLES_ROLES_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [ROLES] ([RoleId]) ON DELETE CASCADE
);
GO


CREATE TABLE [CHATSESSIONS] (
    [SessionID] int NOT NULL IDENTITY,
    [StartedAt] datetime2 NOT NULL,
    [EndedAt] datetime2 NULL,
    [UserId] int NOT NULL,
    CONSTRAINT [PK_CHATSESSIONS] PRIMARY KEY ([SessionID]),
    CONSTRAINT [FK_CHATSESSIONS_ACCOUNTS_UserId] FOREIGN KEY ([UserId]) REFERENCES [ACCOUNTS] ([UserId]) ON DELETE CASCADE
);
GO


CREATE TABLE [DISCOUNTPROGRAMAUDITS] (
    [AuditID] int NOT NULL IDENTITY,
    [ProgramID] int NOT NULL,
    [ActionType] nvarchar(max) NOT NULL,
    [OldValues] nvarchar(max) NULL,
    [NewValues] nvarchar(max) NULL,
    [ChangedByUserId] int NOT NULL,
    [ChangedAt] datetime2 NOT NULL,
    [DiscountProgramProgramID] int NOT NULL,
    [ChangedByAccountUserId] int NOT NULL,
    CONSTRAINT [PK_DISCOUNTPROGRAMAUDITS] PRIMARY KEY ([AuditID]),
    CONSTRAINT [FK_DISCOUNTPROGRAMAUDITS_ACCOUNTS_ChangedByAccountUserId] FOREIGN KEY ([ChangedByAccountUserId]) REFERENCES [ACCOUNTS] ([UserId]) ON DELETE CASCADE,
    CONSTRAINT [FK_DISCOUNTPROGRAMAUDITS_DISCOUNTPROGRAMS_DiscountProgramProgramID] FOREIGN KEY ([DiscountProgramProgramID]) REFERENCES [DISCOUNTPROGRAMS] ([ProgramID]) ON DELETE CASCADE
);
GO


CREATE TABLE [INVENTORYTRANSACTIONS] (
    [TransactionID] int NOT NULL IDENTITY,
    [VariantID] int NOT NULL,
    [Quantity] int NOT NULL,
    [StockAfterTransaction] int NOT NULL,
    [TransactionType] nvarchar(450) NOT NULL,
    [ReferenceID] nvarchar(max) NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NULL,
    CONSTRAINT [PK_INVENTORYTRANSACTIONS] PRIMARY KEY ([TransactionID]),
    CONSTRAINT [FK_INVENTORYTRANSACTIONS_ACCOUNTS_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [ACCOUNTS] ([UserId]),
    CONSTRAINT [FK_INVENTORYTRANSACTIONS_PRODUCTVARIANTS_VariantID] FOREIGN KEY ([VariantID]) REFERENCES [PRODUCTVARIANTS] ([VariantID]) ON DELETE CASCADE
);
GO


CREATE TABLE [CARTITEMS] (
    [CartItemID] int NOT NULL IDENTITY,
    [Quantity] int NOT NULL,
    [CartID] int NOT NULL,
    [VariantID] int NOT NULL,
    [AddedAt] datetime2 NULL,
    CONSTRAINT [PK_CARTITEMS] PRIMARY KEY ([CartItemID]),
    CONSTRAINT [FK_CARTITEMS_CARTS_CartID] FOREIGN KEY ([CartID]) REFERENCES [CARTS] ([CartID]) ON DELETE CASCADE,
    CONSTRAINT [FK_CARTITEMS_PRODUCTVARIANTS_VariantID] FOREIGN KEY ([VariantID]) REFERENCES [PRODUCTVARIANTS] ([VariantID]) ON DELETE CASCADE
);
GO


CREATE TABLE [ORDERS] (
    [OrderID] int NOT NULL IDENTITY,
    [OrderCode] nvarchar(450) NOT NULL,
    [TrackingNumber] nvarchar(max) NULL,
    [OrderDate] datetime2 NOT NULL,
    [OrderEmail] nvarchar(max) NOT NULL,
    [ShippingAddressId] int NULL,
    [ShippingRecipientName] nvarchar(max) NOT NULL,
    [ShippingPhone] nvarchar(max) NOT NULL,
    [ShippingAddress] nvarchar(max) NOT NULL,
    [ShippingWard] nvarchar(max) NOT NULL,
    [ShippingDistrict] nvarchar(max) NOT NULL,
    [ShippingProvince] nvarchar(max) NOT NULL,
    [ShippingFullAddress] nvarchar(max) NOT NULL,
    [DeliveryNote] nvarchar(max) NULL,
    [PaymentStatus] nvarchar(max) NOT NULL,
    [PaymentMethod] nvarchar(max) NOT NULL,
    [OrderStatus] nvarchar(450) NOT NULL,
    [DeliveryType] int NOT NULL,
    [DeliveryTypeSnapshot] nvarchar(max) NULL,
    [CouponCodeSnapshot] nvarchar(max) NULL,
    [ShippingProviderSnapshot] nvarchar(max) NULL,
    [TotalWeightSnapshot] int NULL,
    [TotalAmount] numeric(18,2) NOT NULL,
    [ShippingFee] numeric(18,2) NOT NULL,
    [DiscountAmount] numeric(18,2) NOT NULL,
    [FinalAmount] numeric(18,2) NOT NULL,
    [CustomerId] int NULL,
    [CartID] int NOT NULL,
    [AssignedShipperId] int NULL,
    [AssignedAt] datetime2 NULL,
    [ShippingStartedAt] datetime2 NULL,
    [DeliveredAt] datetime2 NULL,
    [DeliveryFailureReasonCode] nvarchar(max) NULL,
    [DeliveryFailureReason] nvarchar(max) NULL,
    [DeliveryAttemptCount] int NOT NULL,
    [NextDeliveryDate] datetime2 NULL,
    [DeliveryRescheduleReason] nvarchar(max) NULL,
    [LastDeliveryAttemptAt] datetime2 NULL,
    CONSTRAINT [PK_ORDERS] PRIMARY KEY ([OrderID]),
    CONSTRAINT [FK_ORDERS_ACCOUNTS_AssignedShipperId] FOREIGN KEY ([AssignedShipperId]) REFERENCES [ACCOUNTS] ([UserId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ORDERS_CARTS_CartID] FOREIGN KEY ([CartID]) REFERENCES [CARTS] ([CartID]) ON DELETE CASCADE,
    CONSTRAINT [FK_ORDERS_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([CustomerId])
);
GO


CREATE TABLE [SHIPPINGADDRESSES] (
    [AddressID] int NOT NULL IDENTITY,
    [AddressName] nvarchar(50) NULL,
    [RecipientName] nvarchar(max) NOT NULL,
    [ReceiverPhone] nvarchar(max) NOT NULL,
    [AddressLine] nvarchar(max) NOT NULL,
    [Ward] nvarchar(max) NOT NULL,
    [District] nvarchar(max) NOT NULL,
    [Province] nvarchar(max) NOT NULL,
    [ProvinceId] int NULL,
    [DistrictId] int NULL,
    [WardId] int NULL,
    [Note] nvarchar(max) NULL,
    [IsDefault] bit NOT NULL,
    [Latitude] numeric(9,6) NULL,
    [Longitude] numeric(9,6) NULL,
    [CustomerId] int NOT NULL,
    CONSTRAINT [PK_SHIPPINGADDRESSES] PRIMARY KEY ([AddressID]),
    CONSTRAINT [FK_SHIPPINGADDRESSES_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([CustomerId]) ON DELETE CASCADE,
    CONSTRAINT [FK_SHIPPINGADDRESSES_DISTRICTS_DistrictId] FOREIGN KEY ([DistrictId]) REFERENCES [DISTRICTS] ([DistrictId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SHIPPINGADDRESSES_PROVINCES_ProvinceId] FOREIGN KEY ([ProvinceId]) REFERENCES [PROVINCES] ([ProvinceId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SHIPPINGADDRESSES_WARDS_WardId] FOREIGN KEY ([WardId]) REFERENCES [WARDS] ([WardId]) ON DELETE NO ACTION
);
GO


CREATE TABLE [CHATMESSAGES] (
    [MessageID] int NOT NULL IDENTITY,
    [Content] nvarchar(max) NOT NULL,
    [Timestamp] datetime2 NOT NULL,
    [IsFromUser] bit NOT NULL,
    [SessionID] int NOT NULL,
    CONSTRAINT [PK_CHATMESSAGES] PRIMARY KEY ([MessageID]),
    CONSTRAINT [FK_CHATMESSAGES_CHATSESSIONS_SessionID] FOREIGN KEY ([SessionID]) REFERENCES [CHATSESSIONS] ([SessionID]) ON DELETE CASCADE
);
GO


CREATE TABLE [COUPONUSAGES] (
    [UsageID] int NOT NULL IDENTITY,
    [CouponID] int NOT NULL,
    [CustomerId] int NULL,
    [OrderID] int NOT NULL,
    [UsedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_COUPONUSAGES] PRIMARY KEY ([UsageID]),
    CONSTRAINT [FK_COUPONUSAGES_COUPONS_CouponID] FOREIGN KEY ([CouponID]) REFERENCES [COUPONS] ([CouponID]) ON DELETE CASCADE,
    CONSTRAINT [FK_COUPONUSAGES_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([CustomerId]),
    CONSTRAINT [FK_COUPONUSAGES_ORDERS_OrderID] FOREIGN KEY ([OrderID]) REFERENCES [ORDERS] ([OrderID]) ON DELETE CASCADE
);
GO


CREATE TABLE [GOODSISSUES] (
    [IssueID] int NOT NULL IDENTITY,
    [IssueDate] datetime2 NOT NULL,
    [Reason] nvarchar(max) NOT NULL,
    [TotalValue] numeric(18,2) NOT NULL,
    [OrderID] int NULL,
    CONSTRAINT [PK_GOODSISSUES] PRIMARY KEY ([IssueID]),
    CONSTRAINT [FK_GOODSISSUES_ORDERS_OrderID] FOREIGN KEY ([OrderID]) REFERENCES [ORDERS] ([OrderID])
);
GO


CREATE TABLE [ORDERDETAILS] (
    [OrderDetailID] int NOT NULL IDENTITY,
    [Quantity] int NOT NULL,
    [UnitPrice] numeric(18,2) NOT NULL,
    [OrderID] int NOT NULL,
    [VariantID] int NOT NULL,
    [ProductNameSnapshot] nvarchar(max) NOT NULL,
    [SizeCodeSnapshot] nvarchar(max) NOT NULL,
    [ColorNameSnapshot] nvarchar(max) NOT NULL,
    [SKUSnapshot] nvarchar(max) NOT NULL,
    [WeightInGramsSnapshot] int NOT NULL,
    CONSTRAINT [PK_ORDERDETAILS] PRIMARY KEY ([OrderDetailID]),
    CONSTRAINT [FK_ORDERDETAILS_ORDERS_OrderID] FOREIGN KEY ([OrderID]) REFERENCES [ORDERS] ([OrderID]) ON DELETE CASCADE,
    CONSTRAINT [FK_ORDERDETAILS_PRODUCTVARIANTS_VariantID] FOREIGN KEY ([VariantID]) REFERENCES [PRODUCTVARIANTS] ([VariantID]) ON DELETE CASCADE
);
GO


CREATE TABLE [ORDERSTATUSHISTORY] (
    [HistoryID] int NOT NULL IDENTITY,
    [OldStatus] nvarchar(max) NULL,
    [NewStatus] nvarchar(max) NOT NULL,
    [ActionType] nvarchar(max) NULL,
    [Note] nvarchar(max) NULL,
    [ChangedAt] datetime2 NULL,
    [ChangedBy] int NULL,
    [OrderID] int NOT NULL,
    CONSTRAINT [PK_ORDERSTATUSHISTORY] PRIMARY KEY ([HistoryID]),
    CONSTRAINT [FK_ORDERSTATUSHISTORY_ACCOUNTS_ChangedBy] FOREIGN KEY ([ChangedBy]) REFERENCES [ACCOUNTS] ([UserId]),
    CONSTRAINT [FK_ORDERSTATUSHISTORY_ORDERS_OrderID] FOREIGN KEY ([OrderID]) REFERENCES [ORDERS] ([OrderID]) ON DELETE CASCADE
);
GO


CREATE TABLE [REVIEWS] (
    [ReviewID] int NOT NULL IDENTITY,
    [Comment] nvarchar(max) NOT NULL,
    [Rating] int NOT NULL,
    [ReviewDate] datetime2 NOT NULL,
    [IsApproved] bit NOT NULL,
    [OrderID] int NOT NULL,
    [ProductID] int NOT NULL,
    [VariantID] int NULL,
    [CustomerId] int NOT NULL,
    CONSTRAINT [PK_REVIEWS] PRIMARY KEY ([ReviewID]),
    CONSTRAINT [FK_REVIEWS_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([CustomerId]) ON DELETE CASCADE,
    CONSTRAINT [FK_REVIEWS_ORDERS_OrderID] FOREIGN KEY ([OrderID]) REFERENCES [ORDERS] ([OrderID]) ON DELETE CASCADE,
    CONSTRAINT [FK_REVIEWS_PRODUCTS_ProductID] FOREIGN KEY ([ProductID]) REFERENCES [PRODUCTS] ([ProductID]) ON DELETE CASCADE,
    CONSTRAINT [FK_REVIEWS_PRODUCTVARIANTS_VariantID] FOREIGN KEY ([VariantID]) REFERENCES [PRODUCTVARIANTS] ([VariantID])
);
GO


CREATE TABLE [SHIPMENTS] (
    [ShipmentId] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [ShippingProviderId] int NOT NULL,
    [TrackingCode] nvarchar(max) NULL,
    [ProviderReferenceId] nvarchar(max) NULL,
    [ShippingFee] numeric(18,2) NOT NULL,
    [Status] nvarchar(max) NOT NULL,
    [LastError] nvarchar(max) NULL,
    [LastAttemptAt] datetime2 NULL,
    [RetryCount] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_SHIPMENTS] PRIMARY KEY ([ShipmentId]),
    CONSTRAINT [FK_SHIPMENTS_ORDERS_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [ORDERS] ([OrderID]) ON DELETE CASCADE,
    CONSTRAINT [FK_SHIPMENTS_SHIPPINGPROVIDERS_ShippingProviderId] FOREIGN KEY ([ShippingProviderId]) REFERENCES [SHIPPINGPROVIDERS] ([ShippingProviderId]) ON DELETE CASCADE
);
GO


CREATE TABLE [TRANSACTIONS] (
    [Id] int NOT NULL IDENTITY,
    [ProviderTransactionId] nvarchar(450) NULL,
    [Amount] numeric(18,2) NOT NULL,
    [Status] nvarchar(max) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [RawResponse] nvarchar(max) NULL,
    [OrderId] int NOT NULL,
    [Currency] nvarchar(max) NOT NULL,
    [IdempotencyKey] nvarchar(max) NULL,
    [Provider] nvarchar(max) NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [RowVersion] rowversion NULL,
    CONSTRAINT [PK_TRANSACTIONS] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TRANSACTIONS_ORDERS_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [ORDERS] ([OrderID]) ON DELETE CASCADE
);
GO


CREATE TABLE [GOODSISSUEDETAILS] (
    [IssueDetailID] int NOT NULL IDENTITY,
    [Quantity] int NOT NULL,
    [UnitPrice] numeric(18,2) NOT NULL,
    [IssueID] int NOT NULL,
    [VariantID] int NOT NULL,
    CONSTRAINT [PK_GOODSISSUEDETAILS] PRIMARY KEY ([IssueDetailID]),
    CONSTRAINT [FK_GOODSISSUEDETAILS_GOODSISSUES_IssueID] FOREIGN KEY ([IssueID]) REFERENCES [GOODSISSUES] ([IssueID]) ON DELETE CASCADE,
    CONSTRAINT [FK_GOODSISSUEDETAILS_PRODUCTVARIANTS_VariantID] FOREIGN KEY ([VariantID]) REFERENCES [PRODUCTVARIANTS] ([VariantID]) ON DELETE CASCADE
);
GO


CREATE TABLE [REVIEWHELPFULVOTES] (
    [VoteID] int NOT NULL IDENTITY,
    [ReviewID] int NOT NULL,
    [CustomerId] int NOT NULL,
    [VotedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_REVIEWHELPFULVOTES] PRIMARY KEY ([VoteID]),
    CONSTRAINT [FK_REVIEWHELPFULVOTES_CUSTOMERS_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [CUSTOMERS] ([CustomerId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_REVIEWHELPFULVOTES_REVIEWS_ReviewID] FOREIGN KEY ([ReviewID]) REFERENCES [REVIEWS] ([ReviewID]) ON DELETE CASCADE
);
GO


CREATE TABLE [REVIEWIMAGES] (
    [ImageID] int NOT NULL IDENTITY,
    [ImageURL] nvarchar(max) NOT NULL,
    [ReviewID] int NOT NULL,
    CONSTRAINT [PK_REVIEWIMAGES] PRIMARY KEY ([ImageID]),
    CONSTRAINT [FK_REVIEWIMAGES_REVIEWS_ReviewID] FOREIGN KEY ([ReviewID]) REFERENCES [REVIEWS] ([ReviewID]) ON DELETE CASCADE
);
GO


CREATE TABLE [SHIPMENTEVENTS] (
    [ShipmentEventId] int NOT NULL IDENTITY,
    [ShipmentId] int NOT NULL,
    [Status] nvarchar(max) NOT NULL,
    [ProviderStatus] nvarchar(max) NULL,
    [Description] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_SHIPMENTEVENTS] PRIMARY KEY ([ShipmentEventId]),
    CONSTRAINT [FK_SHIPMENTEVENTS_SHIPMENTS_ShipmentId] FOREIGN KEY ([ShipmentId]) REFERENCES [SHIPMENTS] ([ShipmentId]) ON DELETE CASCADE
);
GO


CREATE INDEX [IX_ACCOUNTROLES_RoleId] ON [ACCOUNTROLES] ([RoleId]);
GO


CREATE UNIQUE INDEX [IX_ACCOUNTS_CustomerId] ON [ACCOUNTS] ([CustomerId]) WHERE [CustomerId] IS NOT NULL;
GO


CREATE UNIQUE INDEX [IX_ACCOUNTS_Email] ON [ACCOUNTS] ([Email]);
GO


CREATE INDEX [IX_CARTITEMS_VariantID] ON [CARTITEMS] ([VariantID]);
GO


CREATE UNIQUE INDEX [UQ_CartVariant] ON [CARTITEMS] ([CartID], [VariantID]);
GO


CREATE UNIQUE INDEX [UX_Cart_Active] ON [CARTS] ([CustomerId]) WHERE [CustomerId] IS NOT NULL AND [Status] = 'Active';
GO


CREATE UNIQUE INDEX [UX_Carts_SessionKey] ON [CARTS] ([SessionKey]) WHERE [SessionKey] IS NOT NULL;
GO


CREATE INDEX [IX_Categories_CategoryName] ON [CATEGORIES] ([CategoryName]);
GO


CREATE INDEX [IX_Categories_ParentCategoryId] ON [CATEGORIES] ([ParentCategoryID]);
GO


CREATE INDEX [IX_CHATMESSAGES_SessionID] ON [CHATMESSAGES] ([SessionID]);
GO


CREATE INDEX [IX_CHATSESSIONS_UserId] ON [CHATSESSIONS] ([UserId]);
GO


CREATE INDEX [IX_CouponUsages_CouponId] ON [COUPONUSAGES] ([CouponID]);
GO


CREATE INDEX [IX_COUPONUSAGES_CustomerId] ON [COUPONUSAGES] ([CustomerId]);
GO


CREATE INDEX [IX_COUPONUSAGES_OrderID] ON [COUPONUSAGES] ([OrderID]);
GO


CREATE UNIQUE INDEX [UQ_Coupon_Order] ON [COUPONUSAGES] ([CouponID], [OrderID]);
GO


CREATE INDEX [IX_CUSTOMERS_MembershipID] ON [CUSTOMERS] ([MembershipID]);
GO


CREATE INDEX [IX_DISCOUNTPROGRAMAUDITS_ChangedByAccountUserId] ON [DISCOUNTPROGRAMAUDITS] ([ChangedByAccountUserId]);
GO


CREATE INDEX [IX_DISCOUNTPROGRAMAUDITS_DiscountProgramProgramID] ON [DISCOUNTPROGRAMAUDITS] ([DiscountProgramProgramID]);
GO


CREATE INDEX [IX_DISTRICTS_ProvinceId] ON [DISTRICTS] ([ProvinceId]);
GO


CREATE INDEX [IX_GOODSISSUEDETAILS_VariantID] ON [GOODSISSUEDETAILS] ([VariantID]);
GO


CREATE UNIQUE INDEX [UQ_IssueVariant] ON [GOODSISSUEDETAILS] ([IssueID], [VariantID]);
GO


CREATE INDEX [IX_GOODSISSUES_OrderID] ON [GOODSISSUES] ([OrderID]);
GO


CREATE INDEX [IX_GOODSRECEIPTDETAILS_VariantID] ON [GOODSRECEIPTDETAILS] ([VariantID]);
GO


CREATE UNIQUE INDEX [UQ_ReceiptVariant] ON [GOODSRECEIPTDETAILS] ([ReceiptID], [VariantID]);
GO


CREATE INDEX [IX_GOODSRECEIPTS_SupplierID] ON [GOODSRECEIPTS] ([SupplierID]);
GO


CREATE INDEX [IX_INVENTORYTRANSACTIONS_CreatedBy] ON [INVENTORYTRANSACTIONS] ([CreatedBy]);
GO


CREATE INDEX [IX_InventoryTx_VariantId] ON [INVENTORYTRANSACTIONS] ([VariantID], [TransactionType]);
GO


CREATE INDEX [IX_OrderDetails_VariantId] ON [ORDERDETAILS] ([VariantID]);
GO


CREATE UNIQUE INDEX [UQ_OrderVariant] ON [ORDERDETAILS] ([OrderID], [VariantID]);
GO


CREATE INDEX [IX_ORDERS_AssignedShipperId] ON [ORDERS] ([AssignedShipperId]);
GO


CREATE INDEX [IX_Orders_CustomerId] ON [ORDERS] ([CustomerId], [OrderDate]);
GO


CREATE INDEX [IX_Orders_CustomerId_OrderDate] ON [ORDERS] ([CustomerId], [OrderDate]);
GO


CREATE UNIQUE INDEX [IX_ORDERS_OrderCode] ON [ORDERS] ([OrderCode]);
GO


CREATE INDEX [IX_Orders_OrderStatus] ON [ORDERS] ([OrderStatus], [OrderDate]);
GO


CREATE INDEX [IX_Orders_ShippingAddressId] ON [ORDERS] ([ShippingAddressId]);
GO


CREATE UNIQUE INDEX [UX_Order_Cart] ON [ORDERS] ([CartID]);
GO


CREATE INDEX [IX_ORDERSTATUSHISTORY_ChangedBy] ON [ORDERSTATUSHISTORY] ([ChangedBy]);
GO


CREATE INDEX [IX_ORDERSTATUSHISTORY_OrderID] ON [ORDERSTATUSHISTORY] ([OrderID]);
GO


CREATE UNIQUE INDEX [IX_ProcessedWebhooks_Provider_WebhookId] ON [ProcessedWebhooks] ([Provider], [WebhookId]);
GO


CREATE UNIQUE INDEX [UX_ProductImage_Order] ON [PRODUCTIMAGES] ([VariantID], [DisplayOrder]);
GO


CREATE INDEX [IX_PRODUCTRELATIONSHIPS_LinkedProductID] ON [PRODUCTRELATIONSHIPS] ([LinkedProductID]);
GO


CREATE INDEX [IX_Products_CategoryId] ON [PRODUCTS] ([CategoryID]);
GO


CREATE INDEX [IX_PRODUCTS_ProgramID] ON [PRODUCTS] ([ProgramID]);
GO


CREATE INDEX [IX_Products_SearchNormalizedName] ON [PRODUCTS] ([SearchNormalizedName]);
GO


CREATE UNIQUE INDEX [IX_PRODUCTS_Slug] ON [PRODUCTS] ([Slug]);
GO


CREATE INDEX [IX_ProductVariants_ColorId] ON [PRODUCTVARIANTS] ([ColorID]);
GO


CREATE INDEX [IX_ProductVariants_ProductId] ON [PRODUCTVARIANTS] ([ProductID]);
GO


CREATE INDEX [IX_ProductVariants_SizeId] ON [PRODUCTVARIANTS] ([SizeID]);
GO


CREATE UNIQUE INDEX [IX_PRODUCTVARIANTS_SKU] ON [PRODUCTVARIANTS] ([SKU]);
GO


CREATE UNIQUE INDEX [UQ_ProductVariant] ON [PRODUCTVARIANTS] ([ProductID], [SizeID], [ColorID]);
GO


CREATE INDEX [IX_REVIEWHELPFULVOTES_CustomerId] ON [REVIEWHELPFULVOTES] ([CustomerId]);
GO


CREATE INDEX [IX_ReviewHelpfulVotes_ReviewId] ON [REVIEWHELPFULVOTES] ([ReviewID]);
GO


CREATE UNIQUE INDEX [UX_ReviewHelpfulVote_Unique] ON [REVIEWHELPFULVOTES] ([ReviewID], [CustomerId]);
GO


CREATE INDEX [IX_REVIEWIMAGES_ReviewID] ON [REVIEWIMAGES] ([ReviewID]);
GO


CREATE INDEX [IX_REVIEWS_CustomerId] ON [REVIEWS] ([CustomerId]);
GO


CREATE INDEX [IX_Reviews_ProductId] ON [REVIEWS] ([ProductID]);
GO


CREATE INDEX [IX_REVIEWS_VariantID] ON [REVIEWS] ([VariantID]);
GO


CREATE UNIQUE INDEX [UQ_Order_Product_Review] ON [REVIEWS] ([OrderID], [ProductID]);
GO


CREATE INDEX [IX_SEARCHLOGS_NormalizedKeyword] ON [SEARCHLOGS] ([NormalizedKeyword]);
GO


CREATE INDEX [IX_SEARCHLOGS_ResultCount] ON [SEARCHLOGS] ([ResultCount]);
GO


CREATE INDEX [IX_SEARCHLOGS_SearchedAt] ON [SEARCHLOGS] ([SearchedAt]);
GO


CREATE INDEX [IX_SHIPMENTEVENTS_ShipmentId] ON [SHIPMENTEVENTS] ([ShipmentId]);
GO


CREATE UNIQUE INDEX [IX_SHIPMENTS_OrderId] ON [SHIPMENTS] ([OrderId]);
GO


CREATE INDEX [IX_SHIPMENTS_ShippingProviderId] ON [SHIPMENTS] ([ShippingProviderId]);
GO


CREATE UNIQUE INDEX [UX_Active_Shipment_Per_Order] ON [SHIPMENTS] ([OrderId], [ShippingProviderId]) WHERE [Status] != 'Cancelled';
GO


CREATE INDEX [IX_SHIPPINGADDRESSES_DistrictId] ON [SHIPPINGADDRESSES] ([DistrictId]);
GO


CREATE INDEX [IX_SHIPPINGADDRESSES_ProvinceId] ON [SHIPPINGADDRESSES] ([ProvinceId]);
GO


CREATE INDEX [IX_SHIPPINGADDRESSES_WardId] ON [SHIPPINGADDRESSES] ([WardId]);
GO


CREATE UNIQUE INDEX [UX_DefaultAddress] ON [SHIPPINGADDRESSES] ([CustomerId]) WHERE [IsDefault] = 1;
GO


CREATE INDEX [IX_ShippingZoneDistricts_DistrictId] ON [ShippingZoneDistricts] ([DistrictId]);
GO


CREATE INDEX [IX_ShippingZoneDistricts_ShippingZoneId] ON [ShippingZoneDistricts] ([ShippingZoneId]);
GO


CREATE INDEX [IX_ShippingZoneProvinces_ProvinceId] ON [ShippingZoneProvinces] ([ProvinceId]);
GO


CREATE INDEX [IX_ShippingZoneProvinces_ShippingZoneId] ON [ShippingZoneProvinces] ([ShippingZoneId]);
GO


CREATE INDEX [IX_SystemAlerts_CreatedAt] ON [SystemAlerts] ([CreatedAt]);
GO


CREATE INDEX [IX_SystemAlerts_IsRead] ON [SystemAlerts] ([IsRead]);
GO


CREATE INDEX [IX_SystemAuditLogs_Action] ON [SystemAuditLogs] ([Action]);
GO


CREATE INDEX [IX_SystemAuditLogs_AdminId] ON [SystemAuditLogs] ([AdminId]);
GO


CREATE INDEX [IX_SystemAuditLogs_CreatedAt] ON [SystemAuditLogs] ([CreatedAt]);
GO


CREATE INDEX [IX_SystemAuditLogs_IsSuccess] ON [SystemAuditLogs] ([IsSuccess]);
GO


CREATE UNIQUE INDEX [IX_TRANSACTIONS_ProviderTransactionId] ON [TRANSACTIONS] ([ProviderTransactionId]) WHERE [ProviderTransactionId] IS NOT NULL;
GO


CREATE UNIQUE INDEX [UX_One_Success_Transaction_Per_Order] ON [TRANSACTIONS] ([OrderId]) WHERE [Status] = 'Success';
GO


CREATE INDEX [IX_WARDS_DistrictId] ON [WARDS] ([DistrictId]);
GO


CREATE INDEX [IX_WEBHOOKAUDITS_CreatedAt] ON [WEBHOOKAUDITS] ([CreatedAt]);
GO


CREATE INDEX [IX_WEBHOOKAUDITS_ProviderCode] ON [WEBHOOKAUDITS] ([ProviderCode]);
GO


CREATE INDEX [IX_WEBHOOKAUDITS_Signature] ON [WEBHOOKAUDITS] ([Signature]);
GO


CREATE INDEX [IX_WebhookDeadLetters_CreatedAt] ON [WebhookDeadLetters] ([CreatedAt]);
GO


CREATE INDEX [IX_WebhookDeadLetters_IsPermanentFailure] ON [WebhookDeadLetters] ([IsPermanentFailure]);
GO


CREATE INDEX [IX_WebhookDeadLetters_IsResolved] ON [WebhookDeadLetters] ([IsResolved]);
GO


CREATE INDEX [IX_WebhookDeadLetters_PayloadHash] ON [WebhookDeadLetters] ([PayloadHash]);
GO


CREATE INDEX [IX_WebhookDeadLetters_RetryCount] ON [WebhookDeadLetters] ([RetryCount]);
GO


