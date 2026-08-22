using Microsoft.AspNetCore.Http;

namespace ClothingStore.Services.Shipping;

public interface IWebhookValidator
{
    bool Validate(HttpRequest request, string body);
}
