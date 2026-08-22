using System.Text.Json;
using System.Text;
using ClothingStore.Models.Configurations;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace ClothingStore.Services.Shipping;

public class MockWebhookGeneratorService(
    IHttpClientFactory httpClientFactory,
    IOptions<GhnSettings> ghnSettings,
    DemoFailureService failureService,
    ILogger<MockWebhookGeneratorService> logger)
{
    public async Task SendWebhookAsync(string trackingCode, string providerStatus, string description)
    {
        var payloadObj = new
        {
            OrderCode = trackingCode,
            Status = providerStatus,
            Description = description,
            Time = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        string jsonPayload = JsonSerializer.Serialize(payloadObj);

        // Sign the payload
        string secret = ghnSettings.Value.WebhookSecret;
        if (failureService.ShouldFail(failureService.InvalidWebhookSignaturePercent))
        {
            secret = "INVALID_SECRET"; // Force signature failure
        }

        string signature;
        using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
        {
            var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(jsonPayload));
            signature = Convert.ToHexString(hashBytes).ToLower();
        }

        var client = httpClientFactory.CreateClient();
        // Assume local API runs on same host, or we can just call it if we know the URL.
        // Wait, BackgroundService might not know the absolute URL. 
        // We can pass a configured BaseUrl for Webhook or just use a fixed local url if we know it.
        // Easiest is to inject IConfiguration or use a fixed "https://localhost:7198/api/webhook/ghn"
        // But ports vary.
        // Better: Use the standard way: Call the processing logic directly?
        // No, prompt says: "Gọi POST /api/webhooks/ghn qua HttpClient nội bộ. Mục tiêu: Toàn bộ Webhook Validation... đều được test như Production."
        
        // We use the applicationUrl from launchSettings.json
        var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:5032/api/webhook/ghn");
        request.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
        request.Headers.Add("X-GHN-SIGNATURE", signature);

        try
        {
            var response = await client.SendAsync(request);
            logger.LogInformation("Sent Mock Webhook. TrackingCode: {TrackingCode}. Status: {StatusCode}", trackingCode, response.StatusCode);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send mock webhook");
        }
    }
}
