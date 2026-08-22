using ClothingStore.Models.Entities;

namespace ClothingStore.Services.Shipping;

public class MockShippingFeeService : IShippingFeeService
{
    public DeliveryType DeliveryType => DeliveryType.ThirdParty;

    public Task<decimal> CalculateFeeAsync(decimal subTotal, int totalWeight, int? provinceId, int? districtId, int? wardId)
    {
        // Simple mock fee calculation
        decimal baseFee = 35000m; // Khác tỉnh default

        // We can simulate based on province ID just roughly or hardcode
        // In real mock we might check names but IDs are fine
        if (provinceId == 1) // Assume 1 is inner city / HCM
        {
            baseFee = 15000m;
        }
        else if (provinceId == 2) // Outer city
        {
            baseFee = 25000m;
        }

        // Add 1000 per kg (1000g = 1kg)
        decimal extraFee = (totalWeight / 1000m) * 1000m;

        return Task.FromResult(baseFee + extraFee);
    }
}
