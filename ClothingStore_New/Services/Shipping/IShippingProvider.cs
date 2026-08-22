using ClothingStore.Models.Entities;

namespace ClothingStore.Services.Shipping;

public class ShipmentOptions
{
    public int? Length { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public int? Weight { get; set; }
}

public interface IShippingProvider
{
    string ProviderCode { get; }
    
    Task<CreateShipmentResult> CreateShipmentAsync(Order order, List<OrderDetail> orderDetails, ShippingAddress address, ShipmentOptions? options = null);
    
    Task<TrackingResult> GetTrackingAsync(string trackingCode);
    Task<bool> CancelShipmentAsync(string trackingCode, CancellationToken cancellationToken = default);
}

public class CreateShipmentResult
{
    public bool Success { get; set; }
    public string? TrackingCode { get; set; }
    public string? ProviderReferenceId { get; set; }
    public decimal ShippingFee { get; set; }
    public string? ErrorMessage { get; set; }
}

public class TrackingResult
{
    public bool Success { get; set; }
    public string? Status { get; set; }
    public string? ProviderStatus { get; set; }
    public string? ErrorMessage { get; set; }
}
