using System.Text.Json;
using ClothingStore.Models.Configurations;
using Microsoft.Extensions.Options;

namespace ClothingStore.Services.Shipping.GHN;

public interface IGhnShopValidationService
{
    Task ValidateAndSetDefaultShopAsync();
}

public class GhnShopValidationService : IGhnShopValidationService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly GhnSettings _ghnSettings;
    private readonly ILogger<GhnShopValidationService> _logger;

    public GhnShopValidationService(
        IHttpClientFactory httpClientFactory,
        IOptions<GhnSettings> ghnSettings,
        ILogger<GhnShopValidationService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _ghnSettings = ghnSettings.Value;
        _logger = logger;
    }

    public async Task ValidateAndSetDefaultShopAsync()
    {
        if (string.IsNullOrEmpty(_ghnSettings.Token) || _ghnSettings.Token == "__PLACEHOLDER__")
        {
            _logger.LogWarning("GHN Token is not configured. Skipping Shop Validation.");
            return;
        }

        try
        {
            var client = _httpClientFactory.CreateClient("GHN");
            
            var request = new HttpRequestMessage(HttpMethod.Get, "v2/shop/all");
            request.Headers.Add("Token", _ghnSettings.Token);
            
            // GHN shop/all actually requires a body with pagination even if it's GET/POST.
            // Some versions require JSON body like {"offset":0,"limit":50,"client_phone":""}
            // We use POST to be safe if GET fails, or just GET since the curl worked as GET.
            // Our curl to GET /v2/shop/all worked without a body.
            
            var response = await client.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogError("Failed to validate GHN Shop. Status: {Status}, Error: {Error}", response.StatusCode, error);
                return;
            }

            var content = await response.Content.ReadAsStringAsync();
            var json = JsonDocument.Parse(content);
            
            if (json.RootElement.TryGetProperty("data", out var data) && 
                data.TryGetProperty("shops", out var shops) && 
                shops.ValueKind == JsonValueKind.Array)
            {
                // Find the first active shop
                foreach (var shop in shops.EnumerateArray())
                {
                    var status = shop.GetProperty("status").GetInt32();
                    if (status == 1) // Active
                    {
                        var shopId = shop.GetProperty("_id").GetInt32();
                        _ghnSettings.ShopId = shopId;
                        _logger.LogInformation("Successfully validated and set GHN ShopId to {ShopId}", shopId);
                        return;
                    }
                }
                
                _logger.LogWarning("No active GHN shop found for the provided token.");
            }
            else
            {
                _logger.LogWarning("Invalid response format from GHN Shop Validation: {Content}", content);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred during GHN Shop Validation.");
        }
    }
}
