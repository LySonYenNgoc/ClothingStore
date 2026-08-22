using ClothingStore.Models.Entities;

namespace ClothingStore.Services.Shipping;

public interface IShippingFeeService
{
    DeliveryType DeliveryType { get; }
    Task<decimal> CalculateFeeAsync(decimal subTotal, int totalWeight, int? provinceId, int? districtId, int? wardId);
}
