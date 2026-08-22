using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ClothingStore.Models.Configurations;
using ClothingStore.Models.Entities;
using Microsoft.Extensions.Options;

using Microsoft.Extensions.Caching.Distributed;

namespace ClothingStore.Services.Shipping;

public class GhnShippingProvider : IShippingProvider
{
    private readonly HttpClient _httpClient;
    private readonly ISystemSettingService _systemSettingService;
    private readonly ILogger<GhnShippingProvider> _logger;
    private readonly IDistributedCache _cache;

    public string ProviderCode => "GHN";

    public GhnShippingProvider(
        HttpClient httpClient, 
        ISystemSettingService systemSettingService, 
        ILogger<GhnShippingProvider> logger,
        IDistributedCache cache)
    {
        _httpClient = httpClient;
        _systemSettingService = systemSettingService;
        _logger = logger;
        _cache = cache;
    }

    public async Task<CreateShipmentResult> CreateShipmentAsync(Order order, List<OrderDetail> orderDetails, ShippingAddress address, ShipmentOptions? options = null)
    {
        try
        {
            if (address.DistrictId == null || address.WardId == null)
            {
                return new CreateShipmentResult { Success = false, ErrorMessage = "Thiếu thông tin Quận/Huyện, Phường/Xã." };
            }

            var ghnSettings = await _systemSettingService.GetGhnSettingsAsync();
            
            // Weight calculation: Override > TotalWeightSnapshot > calculated
            int weightToAdd = options?.Weight ?? ghnSettings.DefaultPackagingWeightInGrams;
            int baseWeight = order.TotalWeightSnapshot ?? 
                (orderDetails.Sum(x => x.WeightInGramsSnapshot * x.Quantity));
            int totalWeight = baseWeight > 0 ? baseWeight + weightToAdd : 0;
            
            if (totalWeight <= 0)
            {
                // Gate D.1.1: If weight = 0, fail
                return new CreateShipmentResult { Success = false, ErrorMessage = "Tổng trọng lượng đơn hàng bằng 0. Không thể gửi GHN." };
            }

            var items = orderDetails.Select(x => new
            {
                name = x.ProductNameSnapshot,
                code = x.SKUSnapshot,
                quantity = x.Quantity,
                price = (int)x.UnitPrice,
                weight = x.WeightInGramsSnapshot
            }).ToList();

            var requestBody = new
            {
                payment_type_id = 1, // 1: Shop pays shipping fee (Because FinalAmount already includes shipping fee)
                note = order.DeliveryNote ?? "Cho xem hàng",
                required_note = "CHOXEMHANGKHONGTHU",
                from_name = "Clothing Store",
                from_phone = "0333444555",
                from_address = "Kho trung tâm",
                from_district_id = ghnSettings.FromDistrictId,
                from_ward_code = ghnSettings.FromWardCode,
                return_phone = "0333444555", // Store phone
                return_address = "Kho trung tâm",
                return_district_id = ghnSettings.FromDistrictId, 
                return_ward_code = ghnSettings.FromWardCode,
                client_order_code = order.OrderCode,
                to_name = address.RecipientName,
                to_phone = address.ReceiverPhone,
                to_address = address.AddressLine ?? address.FullAddress,
                to_ward_code = address.WardId.ToString(),
                to_district_id = address.DistrictId.Value,
                cod_amount = order.PaymentMethod == PaymentMethod.COD ? (int)order.FinalAmount : 0,
                content = $"Giao đơn hàng {order.OrderCode}",
                weight = totalWeight,
                length = options?.Length ?? ghnSettings.DefaultPackageLength,
                width = options?.Width ?? ghnSettings.DefaultPackageWidth,
                height = options?.Height ?? ghnSettings.DefaultPackageHeight,
                insurance_value = (int)order.TotalAmount,
                service_id = 0,
                service_type_id = 2, // Standard
                items = items
            };

            var requestBodyJson = JsonSerializer.Serialize(requestBody);
            _logger.LogInformation($"GHN Create Shipment Request: {requestBodyJson}");

            // --- MOCK API CHO QUÁ TRÌNH GIẢ LẬP ---
            if (ghnSettings.Token == "YOUR_SANDBOX_TOKEN" || ghnSettings.Token == "__PLACEHOLDER__")
            {
                _logger.LogInformation("Using MOCK GHN API because Token is YOUR_SANDBOX_TOKEN.");
                await Task.Delay(1000); // Simulate network latency
                string mockTrackingCode = "GHN-MOCK-" + DateTime.Now.Ticks.ToString().Substring(8);
                return new CreateShipmentResult
                {
                    Success = true,
                    TrackingCode = mockTrackingCode,
                    ShippingFee = order.ShippingFee,
                    ProviderReferenceId = DateTime.Now.AddDays(3).ToString("o")
                };
            }
            // --------------------------------------

            var content = new StringContent(requestBodyJson, Encoding.UTF8, "application/json");

            var request = new HttpRequestMessage(HttpMethod.Post, ghnSettings.BaseUrl?.TrimEnd('/') + "/v2/shipping-order/create");
            request.Headers.Add("Token", ghnSettings.Token);
            request.Headers.Add("ShopId", ghnSettings.ShopId.ToString());
            request.Content = content;

            var response = await _httpClient.SendAsync(request);
            var responseString = await response.Content.ReadAsStringAsync();
            _logger.LogInformation($"GHN Create Shipment Response: {responseString}");

            if (!response.IsSuccessStatusCode)
            {
                return new CreateShipmentResult { Success = false, ErrorMessage = $"Lỗi từ GHN: {responseString}" };
            }

            var resultObj = JsonSerializer.Deserialize<JsonElement>(responseString);
            var code = resultObj.GetProperty("code").GetInt32();
            if (code == 200)
            {
                var data = resultObj.GetProperty("data");
                return new CreateShipmentResult
                {
                    Success = true,
                    TrackingCode = data.GetProperty("order_code").GetString(),
                    ShippingFee = data.GetProperty("total_fee").GetDecimal(),
                    ProviderReferenceId = data.GetProperty("expected_delivery_time").GetString() // Dummy use for provider reference
                };
            }

            return new CreateShipmentResult { Success = false, ErrorMessage = $"Lỗi logic từ GHN: {resultObj.GetProperty("message").GetString()}" };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gọi API GHN CreateShipment");
            return new CreateShipmentResult { Success = false, ErrorMessage = $"Exception: {ex.Message}" };
        }
    }

    public async Task<TrackingResult> GetTrackingAsync(string trackingCode)
    {
        try
        {
            var cacheKey = $"GHN_Tracking_{trackingCode}";
            try
            {
                var cachedData = await _cache.GetStringAsync(cacheKey);
                if (!string.IsNullOrEmpty(cachedData))
                {
                    _logger.LogInformation("Tracking {TrackingCode} fetched from Redis Cache.", trackingCode);
                    return JsonSerializer.Deserialize<TrackingResult>(cachedData)!;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis cache failed for GetTrackingAsync. Falling back to GHN API.");
            }

            var requestBody = new { order_code = trackingCode };
            var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
            
            // Note: GHN usually requires Token in header, which is already set in HttpClient.
            var ghnSettings = await _systemSettingService.GetGhnSettingsAsync();
            var request = new HttpRequestMessage(HttpMethod.Post, ghnSettings.BaseUrl?.TrimEnd('/') + "/v2/shipping-order/detail");
            request.Headers.Add("Token", ghnSettings.Token);
            request.Headers.Add("ShopId", ghnSettings.ShopId.ToString());
            request.Content = content;

            var response = await _httpClient.SendAsync(request);
            var responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return new TrackingResult { Success = false, ErrorMessage = $"Lỗi từ GHN: {responseString}" };
            }

            var resultObj = JsonSerializer.Deserialize<JsonElement>(responseString);
            var code = resultObj.GetProperty("code").GetInt32();
            if (code == 200)
            {
                var data = resultObj.GetProperty("data");
                if (data.ValueKind == JsonValueKind.Null)
                {
                    return new TrackingResult { Success = false, ErrorMessage = "Không tìm thấy dữ liệu vận đơn từ GHN." };
                }

                var status = data.GetProperty("status").GetString();
                
                var result = new TrackingResult
                {
                    Success = true,
                    ProviderStatus = status,
                    Status = MapGhnStatusToLocal(status)
                };

                try
                {
                    await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(result), new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Redis cache failed to save GetTrackingAsync.");
                }

                return result;
            }

            return new TrackingResult { Success = false, ErrorMessage = $"Lỗi logic từ GHN: {resultObj.GetProperty("message").GetString()}" };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gọi API GHN GetTrackingAsync");
            return new TrackingResult { Success = false, ErrorMessage = $"Exception: {ex.Message}" };
        }
    }

    private string MapGhnStatusToLocal(string? ghnStatus)
    {
        return ghnStatus switch
        {
            "ready_to_pick" => OrderStatus.Pending,
            "picking" => OrderStatus.Shipping,
            "transporting" => OrderStatus.Shipping,
            "delivered" => OrderStatus.Delivered,
            "delivery_fail" => OrderStatus.Cancelled,
            "cancel" => OrderStatus.Cancelled,
            "returned" => OrderStatus.Cancelled,
            _ => OrderStatus.Shipping
        };
    }

    public async Task<bool> CancelShipmentAsync(string trackingCode, CancellationToken cancellationToken = default)
    {
        try
        {
            var requestBody = new { order_codes = new[] { trackingCode } };
            var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            var ghnSettings = await _systemSettingService.GetGhnSettingsAsync();
            var request = new HttpRequestMessage(HttpMethod.Post, ghnSettings.BaseUrl?.TrimEnd('/') + "/v2/switch-status/cancel");
            request.Headers.Add("Token", ghnSettings.Token);
            request.Headers.Add("ShopId", ghnSettings.ShopId.ToString());
            request.Content = content;

            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Successfully cancelled shipment {TrackingCode} on GHN.", trackingCode);
                return true;
            }

            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Failed to cancel shipment {TrackingCode} on GHN. Status Code: {StatusCode}. Response: {Response}", trackingCode, response.StatusCode, responseBody);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while cancelling shipment {TrackingCode} on GHN.", trackingCode);
            return false;
        }
    }
}
