using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace ClothingStore.Services.Shipping;

public class GhnWebhookValidator(IConfiguration configuration) : IWebhookValidator
{
    public bool Validate(HttpRequest request, string body)
    {
        var secret = configuration["GhnSettings:Token"];
        
        if (string.IsNullOrEmpty(secret))
            return false;

        // GHN typically sends token in header Token or X-GHN-Token
        if (request.Headers.TryGetValue("Token", out var token) && token == secret)
            return true;

        if (request.Headers.TryGetValue("X-GHN-Token", out var xToken) && xToken == secret)
            return true;

        // For Sandbox / Test Webhook from GHN, they might send ClientId or we just validate IP if needed.
        // For strict compliance to the Epic E.2:
        return false;
    }
}
