using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.Models.Entities;

[Table("SHIPPINGPROVIDERS")]
public class ShippingProvider
{
    [Key] public int ShippingProviderId { get; set; }
    public string ProviderCode { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    
    public ICollection<Shipment> Shipments { get; set; } = new List<Shipment>();
}

[Table("SHIPMENTS")]
public class Shipment
{
    [Key] public int ShipmentId { get; set; }
    public int OrderId { get; set; }
    public int ShippingProviderId { get; set; }
    public string? TrackingCode { get; set; }
    public string? ProviderReferenceId { get; set; }
    [Column(TypeName = "numeric(18,2)")] public decimal ShippingFee { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? LastError { get; set; }
    public DateTime? LastAttemptAt { get; set; }
    public int RetryCount { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    [Timestamp] public byte[]? RowVersion { get; set; }

    public Order Order { get; set; } = null!;
    public ShippingProvider ShippingProvider { get; set; } = null!;
    public ICollection<ShipmentEvent> Events { get; set; } = new List<ShipmentEvent>();
}

[Table("SHIPMENTEVENTS")]
public class ShipmentEvent
{
    [Key] public int ShipmentEventId { get; set; }
    public int ShipmentId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ProviderStatus { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Shipment Shipment { get; set; } = null!;
}

[Table("WEBHOOKAUDITS")]
public class WebhookAudit
{
    [Key] public int AuditId { get; set; }
    public string ProviderCode { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string? Signature { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
}

public class ShippingZone
{
    [Key] public int ShippingZoneId { get; set; }
    public string ZoneCode { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    [Column(TypeName = "numeric(18,2)")] public decimal BaseFee { get; set; }
    [Column(TypeName = "numeric(18,2)")] public decimal FeePerKg { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ShippingZoneProvince
{
    [Key] public int Id { get; set; }
    public int ShippingZoneId { get; set; }
    public int ProvinceId { get; set; }
    public ShippingZone ShippingZone { get; set; } = null!;
    public Province Province { get; set; } = null!;
}

public class ShippingZoneDistrict
{
    [Key] public int Id { get; set; }
    public int ShippingZoneId { get; set; }
    public int DistrictId { get; set; }
    public ShippingZone ShippingZone { get; set; } = null!;
    public District District { get; set; } = null!;
}

public class WebhookDeadLetter
{
    [Key] public int DeadLetterId { get; set; }
    public string ProviderCode { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string PayloadHash { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; } = 0;
    public bool IsResolved { get; set; } = false;
    public bool IsPermanentFailure { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}

public enum DeliveryType
{
    Internal = 0,
    ThirdParty = 1
}

public class ProcessedWebhook
{
    [Key] public int Id { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string WebhookId { get; set; } = string.Empty;
    public string TrackingCode { get; set; } = string.Empty;
    public string PayloadHash { get; set; } = string.Empty;
    public string? EventId { get; set; }
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}

public class ShipmentOutbox
{
    [Key] public int Id { get; set; }
    public int OrderId { get; set; }
    public int ShipmentId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public int RetryCount { get; set; } = 0;
    public DateTime? LastAttemptAt { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
    public string? Error { get; set; }
}

public class SystemAlert
{
    [Key] public int AlertId { get; set; }
    public string Severity { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SystemAuditLog
{
    [Key] public int Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public string TargetId { get; set; } = string.Empty;
    public string? AdminUsername { get; set; }
    public int? AdminId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("INVENTORY_RESERVATIONS")]
public class InventoryReservation
{
    [Key] public int ReservationId { get; set; }
    public int OrderId { get; set; }
    public int VariantId { get; set; }
    public int Quantity { get; set; }
    public DateTime ExpiredAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = string.Empty;
    [Timestamp] public byte[]? RowVersion { get; set; }
}



public static class ShipmentStatus
{
    public const string Pending = "Pending";
    public const string ReadyToPick = "ReadyToPick";
    public const string Picking = "Picking";
    public const string InTransit = "InTransit";
    public const string Delivered = "Delivered";
    public const string Failed = "Failed";
    public const string Returned = "Returned";
    public const string Cancelled = "Cancelled";
}


