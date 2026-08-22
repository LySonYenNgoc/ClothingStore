using System.Text.Json.Serialization;

namespace ClothingStore.Models.Webhooks;

public class GhnWebhookPayload
{
    [JsonPropertyName("OrderCode")]
    public string? OrderCode { get; set; }

    [JsonPropertyName("Status")]
    public string? Status { get; set; }

    [JsonPropertyName("Reason")]
    public string? Reason { get; set; }
    
    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    public string? Id { get; set; }
}
