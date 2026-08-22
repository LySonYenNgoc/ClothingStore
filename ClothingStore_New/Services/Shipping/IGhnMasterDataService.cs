namespace ClothingStore.Services.Shipping;

public interface IGhnMasterDataService
{
    Task<IEnumerable<GhnProvince>> GetProvincesAsync();
    Task<IEnumerable<GhnDistrict>> GetDistrictsAsync(int provinceId);
    Task<IEnumerable<GhnWard>> GetWardsAsync(int districtId);
}
