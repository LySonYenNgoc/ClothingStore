using System.Text.Json;
using System.Threading.Channels;
using ClothingStore.Data;
using ClothingStore.Models.Entities;
using ClothingStore.Models.Webhooks;
using ClothingStore.Services.Shipping;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.BackgroundServices;

public class GhnWebhookBackgroundService : BackgroundService
{
    private readonly ChannelReader<GhnWebhookPayload> _channelReader;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<GhnWebhookBackgroundService> _logger;

    public GhnWebhookBackgroundService(
        ChannelReader<GhnWebhookPayload> channelReader,
        IServiceProvider serviceProvider,
        ILogger<GhnWebhookBackgroundService> logger)
    {
        _channelReader = channelReader;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var payload in _channelReader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessWebhookAsync(payload, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing GHN webhook for TrackingCode: {TrackingCode}", payload.OrderCode);
            }
        }
    }

    private async Task ProcessWebhookAsync(GhnWebhookPayload payload, CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();

        var webhookId = payload.Id; // Some unique identifier from GHN payload if available, or generate a hash
        // Since GHN may not send a unique ID, we can use a hash of the payload
        var payloadHash = ComputeSha256Hash(JsonSerializer.Serialize(payload));

        // Use ProcessedWebhook for idempotency
        var existingProcessed = await dbContext.ProcessedWebhooks
            .FirstOrDefaultAsync(w => w.Provider == "GHN" && w.PayloadHash == payloadHash, stoppingToken);

        if (existingProcessed != null)
        {
            _logger.LogInformation("GHN Webhook payload already processed. Hash: {Hash}", payloadHash);
            return;
        }

        var shipment = await dbContext.Shipments
            .Include(s => s.Order)
            .Include(s => s.ShippingProvider)
            .FirstOrDefaultAsync(s => s.TrackingCode == payload.OrderCode, stoppingToken);

        if (shipment == null)
        {
            _logger.LogWarning("Shipment not found for webhook TrackingCode: {TrackingCode}", payload.OrderCode);
            return;
        }

        var newStatus = MapGhnStatusToLocal(payload.Status);

        if (shipment.Status != newStatus)
        {
            shipment.Status = newStatus;
            shipment.UpdatedAt = DateTime.UtcNow;

            if (shipment.Order != null)
            {
                shipment.Order.OrderStatus = newStatus;
                if (newStatus == OrderStatus.Delivered)
                {
                    if (shipment.Order.PaymentMethod == PaymentMethod.COD && shipment.Order.PaymentStatus != PaymentStatus.Paid)
                    {
                        shipment.Order.PaymentStatus = PaymentStatus.Paid;
                    }
                }
            }

            dbContext.ShipmentEvents.Add(new ShipmentEvent
            {
                ShipmentId = shipment.ShipmentId,
                Status = newStatus,
                ProviderStatus = payload.Status,
                Description = $"Webhook status update: {payload.Reason ?? payload.Status}",
                CreatedAt = DateTime.UtcNow
            });
        }

        dbContext.ProcessedWebhooks.Add(new ProcessedWebhook
        {
            Provider = "GHN",
            WebhookId = Guid.NewGuid().ToString(),
            TrackingCode = payload.OrderCode,
            PayloadHash = payloadHash,
            ReceivedAt = DateTime.UtcNow,
            ProcessedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(stoppingToken);
        _logger.LogInformation("Successfully processed GHN webhook for TrackingCode: {TrackingCode}, Status: {Status}", payload.OrderCode, payload.Status);
    }

    private string MapGhnStatusToLocal(string ghnStatus)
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

    private static string ComputeSha256Hash(string rawData)
    {
        using var sha256Hash = System.Security.Cryptography.SHA256.Create();
        var bytes = sha256Hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawData));
        var builder = new System.Text.StringBuilder();
        foreach (var t in bytes)
        {
            builder.Append(t.ToString("x2"));
        }
        return builder.ToString();
    }
}
