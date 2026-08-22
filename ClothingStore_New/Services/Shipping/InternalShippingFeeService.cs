using ClothingStore.Models.Entities;

using ClothingStore.Data;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.Services.Shipping;

public class InternalShippingFeeService : IShippingFeeService
{
    private readonly StoreDbContext _dbContext;

    public DeliveryType DeliveryType => DeliveryType.Internal;

    public InternalShippingFeeService(StoreDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<decimal> CalculateFeeAsync(decimal subTotal, int totalWeight, int? provinceId, int? districtId, int? wardId)
    {
        // Priority 1: District mapping
        if (districtId.HasValue)
        {
            var districtMapping = await _dbContext.Set<ShippingZoneDistrict>()
                .Include(m => m.ShippingZone)
                .FirstOrDefaultAsync(m => m.DistrictId == districtId.Value && m.ShippingZone.IsActive);
                
            if (districtMapping != null)
            {
                return ApplyFreeShippingThreshold(subTotal, Calculate(districtMapping.ShippingZone.BaseFee, districtMapping.ShippingZone.FeePerKg, totalWeight));
            }
        }
        
        // Priority 2: Province mapping
        if (provinceId.HasValue)
        {
            var provinceMapping = await _dbContext.Set<ShippingZoneProvince>()
                .Include(m => m.ShippingZone)
                .FirstOrDefaultAsync(m => m.ProvinceId == provinceId.Value && m.ShippingZone.IsActive);
                
            if (provinceMapping != null)
            {
                return ApplyFreeShippingThreshold(subTotal, Calculate(provinceMapping.ShippingZone.BaseFee, provinceMapping.ShippingZone.FeePerKg, totalWeight));
            }
        }
        
        // Priority 3: Default zone
        var defaultZone = await _dbContext.Set<ShippingZone>()
            .FirstOrDefaultAsync(z => z.IsActive && z.ZoneCode == "DEFAULT");
            
        if (defaultZone != null)
        {
            return ApplyFreeShippingThreshold(subTotal, Calculate(defaultZone.BaseFee, defaultZone.FeePerKg, totalWeight));
        }

        // Fallback: Flat fee 30,000 VND, free for orders > 500,000 VND
        const decimal flatFee = 30_000m;
        const decimal freeShippingThreshold = 500_000m;
        return subTotal >= freeShippingThreshold ? 0m : flatFee;
    }
    
    private decimal Calculate(decimal baseFee, decimal feePerKg, int totalWeightGrams)
    {
        // totalWeight is in grams. Convert to Kg.
        decimal totalWeightKg = totalWeightGrams / 1000m;
        return baseFee + (totalWeightKg * feePerKg);
    }

    private static decimal ApplyFreeShippingThreshold(decimal subTotal, decimal calculatedFee)
    {
        const decimal freeShippingThreshold = 500_000m;
        return subTotal >= freeShippingThreshold ? 0m : calculatedFee;
    }
}
