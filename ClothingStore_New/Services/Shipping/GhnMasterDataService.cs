using System.Text.Json;
using ClothingStore.Models.Configurations;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;

namespace ClothingStore.Services.Shipping;

public class GhnMasterDataService : IGhnMasterDataService
{
    private readonly HttpClient _httpClient;
    private readonly IDistributedCache _cache;
    private readonly ISystemSettingService _systemSettingService;
    private readonly ILogger<GhnMasterDataService> _logger;

    public GhnMasterDataService(
        HttpClient httpClient,
        IDistributedCache cache,
        ISystemSettingService systemSettingService,
        ILogger<GhnMasterDataService> logger)
    {
        _httpClient = httpClient;
        _cache = cache;
        _systemSettingService = systemSettingService;
        _logger = logger;
    }

    private async Task<GhnSettings> GetSettingsAndConfigureClientAsync()
    {
        var settings = await _systemSettingService.GetGhnSettingsAsync();
        if (_httpClient.BaseAddress == null)
        {
            _httpClient.BaseAddress = new Uri(settings.BaseUrl ?? "https://online-gateway.ghn.vn/shiip/public-api/");
            _httpClient.DefaultRequestHeaders.Remove("Token");
            _httpClient.DefaultRequestHeaders.Add("Token", settings.Token);
        }
        return settings;
    }

    public async Task<IEnumerable<GhnProvince>> GetProvincesAsync()
    {
        var settings = await GetSettingsAndConfigureClientAsync();
        var envSuffix = settings.BaseUrl?.Contains("dev") == true ? "sandbox" : "prod";
        var cacheKey = $"ghn_provinces_{envSuffix}";
        try
        {
            var cachedData = await _cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedData))
            {
                return JsonSerializer.Deserialize<IEnumerable<GhnProvince>>(cachedData) ?? Array.Empty<GhnProvince>();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache failed for GetProvincesAsync. Falling back to GHN API.");
        }

        var response = await _httpClient.GetAsync("master-data/province");
        if (response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync();
            var apiResponse = JsonSerializer.Deserialize<GhnBaseResponse<IEnumerable<GhnProvince>>>(content);
            
            if (apiResponse != null && apiResponse.Code == 200 && apiResponse.Data != null)
            {
                var options = new DistributedCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromHours(24));
                    
                try
                {
                    await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(apiResponse.Data), options);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Redis cache failed to save GetProvincesAsync.");
                }
                return apiResponse.Data;
            }
        }

        _logger.LogWarning("Failed to fetch provinces from GHN API.");
        return Array.Empty<GhnProvince>();
    }

    public async Task<IEnumerable<GhnDistrict>> GetDistrictsAsync(int provinceId)
    {
        var settings = await GetSettingsAndConfigureClientAsync();
        var envSuffix = settings.BaseUrl?.Contains("dev") == true ? "sandbox" : "prod";
        var cacheKey = $"ghn_districts_{provinceId}_{envSuffix}";
        try
        {
            var cachedData = await _cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedData))
            {
                return JsonSerializer.Deserialize<IEnumerable<GhnDistrict>>(cachedData) ?? Array.Empty<GhnDistrict>();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache failed for GetDistrictsAsync. Falling back to GHN API.");
        }

        var requestBody = new { province_id = provinceId };
        var requestContent = new StringContent(JsonSerializer.Serialize(requestBody), System.Text.Encoding.UTF8, "application/json");
        
        var response = await _httpClient.PostAsync("master-data/district", requestContent);
        if (response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync();
            var apiResponse = JsonSerializer.Deserialize<GhnBaseResponse<IEnumerable<GhnDistrict>>>(content);

            if (apiResponse != null && apiResponse.Code == 200 && apiResponse.Data != null)
            {
                var options = new DistributedCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromHours(24));

                try
                {
                    await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(apiResponse.Data), options);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Redis cache failed to save GetDistrictsAsync.");
                }
                return apiResponse.Data;
            }
        }

        _logger.LogWarning($"Failed to fetch districts for province {provinceId} from GHN API.");
        return Array.Empty<GhnDistrict>();
    }

    public async Task<IEnumerable<GhnWard>> GetWardsAsync(int districtId)
    {
        var settings = await GetSettingsAndConfigureClientAsync();
        var envSuffix = settings.BaseUrl?.Contains("dev") == true ? "sandbox" : "prod";
        var cacheKey = $"ghn_wards_{districtId}_{envSuffix}";
        try
        {
            var cachedData = await _cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedData))
            {
                return JsonSerializer.Deserialize<IEnumerable<GhnWard>>(cachedData) ?? Array.Empty<GhnWard>();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache failed for GetWardsAsync. Falling back to GHN API.");
        }

        var requestBody = new { district_id = districtId };
        var requestContent = new StringContent(JsonSerializer.Serialize(requestBody), System.Text.Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync("master-data/ward", requestContent);
        if (response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync();
            var apiResponse = JsonSerializer.Deserialize<GhnBaseResponse<IEnumerable<GhnWard>>>(content);

            if (apiResponse != null && apiResponse.Code == 200 && apiResponse.Data != null)
            {
                var options = new DistributedCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromHours(24));

                try
                {
                    await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(apiResponse.Data), options);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Redis cache failed to save GetWardsAsync.");
                }
                return apiResponse.Data;
            }
        }

        _logger.LogWarning($"Failed to fetch wards for district {districtId} from GHN API.");
        return Array.Empty<GhnWard>();
    }
}
