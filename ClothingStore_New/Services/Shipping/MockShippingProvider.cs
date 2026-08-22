using ClothingStore.Models.Entities;

namespace ClothingStore.Services.Shipping;

public class MockShippingProvider(DemoFailureService failureService) : IShippingProvider
{
    public string ProviderCode => "GHN"; // Masquerade as GHN

    public async Task<CreateShipmentResult> CreateShipmentAsync(Order order, List<OrderDetail> orderDetails, ShippingAddress address, ShipmentOptions? options = null)
    {
        if (failureService.ShouldFail(failureService.TimeoutPercent))
        {
            await Task.Delay(10000); // Simulate timeout
            return new CreateShipmentResult { Success = false, ErrorMessage = "Request timed out (Demo)" };
        }

        if (failureService.ShouldFail(failureService.CreateShipmentFailurePercent))
        {
            return new CreateShipmentResult { Success = false, ErrorMessage = "Failed to create shipment (Demo)" };
        }

        return new CreateShipmentResult
        {
            Success = true,
            TrackingCode = $"MOCK-2026-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}",
            ProviderReferenceId = Guid.NewGuid().ToString(),
            ShippingFee = 35000m // Mapped roughly
        };
    }

    public async Task<TrackingResult> GetTrackingAsync(string trackingCode)
    {
        if (failureService.ShouldFail(failureService.TimeoutPercent))
        {
            await Task.Delay(10000);
            return new TrackingResult { Success = false, ErrorMessage = "Request timed out (Demo)" };
        }

        if (failureService.ShouldFail(failureService.TrackingErrorPercent))
        {
            return new TrackingResult { Success = false, ErrorMessage = "Tracking API Error (Demo)" };
        }

        return new TrackingResult
        {
            Success = true,
            Status = "InTransit", // Generic internal status
            ProviderStatus = "delivering" // Mock status
        };
    }

    public async Task<bool> CancelShipmentAsync(string trackingCode, CancellationToken cancellationToken = default)
    {
        if (failureService.ShouldFail(failureService.TimeoutPercent))
        {
            await Task.Delay(10000, cancellationToken);
            return false;
        }

        return true;
    }
}
