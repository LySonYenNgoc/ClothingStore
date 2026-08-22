using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ClothingStore.Models.Configurations;
using ClothingStore.Models.Entities;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Caching.Memory;

namespace ClothingStore.Services.Shipping;

public class GhnShippingFeeService : IShippingFeeService
{
    private readonly HttpClient _httpClient;
    private readonly ISystemSettingService _systemSettingService;
    private readonly ILogger<GhnShippingFeeService> _logger;
    private readonly IMemoryCache _cache;

    public DeliveryType DeliveryType => DeliveryType.ThirdParty;

    public GhnShippingFeeService(
        HttpClient httpClient, 
        ISystemSettingService systemSettingService, 
        ILogger<GhnShippingFeeService> logger,
        IMemoryCache cache)
    {
        _httpClient = httpClient;
        _systemSettingService = systemSettingService;
        _logger = logger;
        _cache = cache;
    }

    public async Task<decimal> CalculateFeeAsync(decimal subTotal, int totalWeight, int? provinceId, int? districtId, int? wardId)
    {
        if (districtId == null || wardId == null)
            throw new ArgumentException("Mã quận và mã phường không được trống khi tính phí GHN.");

        if (totalWeight <= 0) totalWeight = 200; // Fallback for testing if weight is missing
        
        string cacheKey = $"GHNFee_{districtId}_{wardId}_{totalWeight}";

        return await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            
            try
            {
                var ghnSettings = await _systemSettingService.GetGhnSettingsAsync();
                var requestBody = new
                {
                    service_type_id = 2,
                    from_district_id = ghnSettings.FromDistrictId ?? 1442,
                    from_ward_code = ghnSettings.FromWardCode ?? "20102",
                    to_district_id = districtId.Value,
                    to_ward_code = wardId.ToString(),
                    weight = totalWeight <= 0 ? 200 : totalWeight,
                    length = ghnSettings.DefaultPackageLength,
                    width = ghnSettings.DefaultPackageWidth,
                    height = ghnSettings.DefaultPackageHeight,
                    insurance_value = (int)subTotal > 5000000 ? 5000000 : (int)subTotal
                };

                // The prompt says: Do NOT use mock fee. Use Real GHN Fee API.
                // We will call the real API even with sandbox token.
                
                var requestBodyJson = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(requestBodyJson, Encoding.UTF8, "application/json");

                var request = new HttpRequestMessage(HttpMethod.Post, ghnSettings.BaseUrl?.TrimEnd('/') + "/v2/shipping-order/fee");
                request.Headers.Add("Token", ghnSettings.Token);
                request.Headers.Add("ShopId", ghnSettings.ShopId.ToString());
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                var responseString = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning($"GHN Fee API Failed: {responseString}");
                    throw new InvalidOperationException($"Lỗi từ GHN: {responseString}");
                }

                var resultObj = JsonSerializer.Deserialize<JsonElement>(responseString);
                var code = resultObj.GetProperty("code").GetInt32();
                if (code == 200)
                {
                    var fee = resultObj.GetProperty("data").GetProperty("total").GetDecimal();
                    return fee;
                }
                
                throw new InvalidOperationException($"GHN API Error: {responseString}");
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception when calling GHN Fee API");
                throw new InvalidOperationException($"Lỗi hệ thống: {ex.Message}", ex);
            }
        });
    }
}
