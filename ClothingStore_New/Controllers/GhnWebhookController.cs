using System.Text.Json;
using System.Threading.Channels;
using ClothingStore.Models.Webhooks;
using ClothingStore.Services.Shipping;
using Microsoft.AspNetCore.Mvc;

namespace ClothingStore.Controllers;

[ApiController]
[Route("api/webhooks/ghn")]
public class GhnWebhookController : ControllerBase
{
    private readonly IWebhookValidator _webhookValidator;
    private readonly ChannelWriter<GhnWebhookPayload> _channelWriter;
    private readonly ILogger<GhnWebhookController> _logger;

    public GhnWebhookController(
        IWebhookValidator webhookValidator,
        ChannelWriter<GhnWebhookPayload> channelWriter,
        ILogger<GhnWebhookController> logger)
    {
        _webhookValidator = webhookValidator;
        _channelWriter = channelWriter;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> ReceiveWebhook()
    {
        if (!Request.HasJsonContentType())
        {
            _logger.LogWarning("Webhook abuse: Invalid Content-Type.");
            return StatusCode(StatusCodes.Status415UnsupportedMediaType, "Content-Type must be application/json");
        }

        try
        {
            using var reader = new StreamReader(Request.Body);
            var rawPayload = await reader.ReadToEndAsync();
            
            if (rawPayload.Length > 64 * 1024)
            {
                _logger.LogWarning("Webhook payload exceeds 64KB limit.");
                return BadRequest("Payload too large");
            }

            if (string.IsNullOrWhiteSpace(rawPayload))
            {
                _logger.LogWarning("Webhook abuse: Empty payload.");
                return BadRequest("Empty payload");
            }

            if (!_webhookValidator.Validate(Request, rawPayload))
            {
                _logger.LogWarning("Unauthorized Webhook attempt. Invalid or missing signature.");
                return Unauthorized("Invalid signature.");
            }

            var payload = JsonSerializer.Deserialize<GhnWebhookPayload>(rawPayload, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            
            if (payload == null || string.IsNullOrEmpty(payload.OrderCode) || string.IsNullOrEmpty(payload.Status))
            {
                return Ok(); // Acknowledge to stop GHN retries
            }

            var written = _channelWriter.TryWrite(payload);
            if (!written)
            {
                _logger.LogWarning("Webhook channel is full or closed. Payload TrackingCode: {TrackingCode}", payload.OrderCode);
                // Return 503 so GHN retries later
                return StatusCode(503, "Service Unavailable");
            }

            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enqueueing GHN webhook");
            return StatusCode(500, "Internal Server Error");
        }
    }
}
