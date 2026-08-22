using System.Text;
using System.Text.Json;
using ClothingStore.Data;
using ClothingStore.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ClothingStore.Models.Configurations;

namespace ClothingStore.BackgroundServices;

public class WebhookRecoveryService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<WebhookRecoveryService> _logger;

    public WebhookRecoveryService(IServiceProvider serviceProvider, ILogger<WebhookRecoveryService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RecoverDeadLettersAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during Webhook Recovery");
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }

    private async Task RecoverDeadLettersAsync(CancellationToken stoppingToken)
    {
        List<WebhookDeadLetter> deadLetters;
        using (var scope = _serviceProvider.CreateScope())
        {
            var settings = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<ShippingSettings>>();
            int batchSize = settings.CurrentValue.DeadLetterBatchSize > 0 ? settings.CurrentValue.DeadLetterBatchSize : 100;
            var dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
            
            deadLetters = await dbContext.WebhookDeadLetters
                .AsNoTracking()
                .Where(d => !d.IsResolved && !d.IsPermanentFailure)
                .OrderBy(d => d.CreatedAt)
                .Take(batchSize)
                .ToListAsync(stoppingToken);
        }

        if (!deadLetters.Any()) return;

        foreach (var letterInfo in deadLetters)
        {
            if (stoppingToken.IsCancellationRequested) break;

            // Exponential backoff
            double backoffMinutes = 5 * Math.Pow(2, letterInfo.RetryCount);
            if (letterInfo.CreatedAt.AddMinutes(backoffMinutes) > DateTime.UtcNow)
                continue; // Not ready yet

            try
            {
                using var innerScope = _serviceProvider.CreateScope();
                var innerDb = innerScope.ServiceProvider.GetRequiredService<StoreDbContext>();
                
                // Reload entity in new scope
                var letter = await innerDb.WebhookDeadLetters.FindAsync(letterInfo.DeadLetterId);
                if (letter == null || letter.IsResolved || letter.IsPermanentFailure) continue;

                bool success = await ProcessWebhookPayloadAsync(letter.Payload, innerScope.ServiceProvider);
                
                if (success)
                {
                    letter.IsResolved = true;
                    letter.ResolvedAt = DateTime.UtcNow;
                }
                else
                {
                    letter.RetryCount++;
                    var settings = innerScope.ServiceProvider.GetRequiredService<IOptionsMonitor<ShippingSettings>>();
                    int maxRetry = settings.CurrentValue.MaxDeadLetterRetry > 0 ? settings.CurrentValue.MaxDeadLetterRetry : 6;
                    
                    if (letter.RetryCount >= maxRetry)
                    {
                        letter.IsPermanentFailure = true;
                        _logger.LogWarning("Dead letter {DeadLetterId} has exceeded max retries ({MaxRetry}). Marking as permanent failure.", letter.DeadLetterId, maxRetry);
                    }
                }
                await innerDb.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to recover dead letter {DeadLetterId}", letterInfo.DeadLetterId);
            }
        }
    }

    private async Task<bool> ProcessWebhookPayloadAsync(string payloadText, IServiceProvider serviceProvider)
    {
        var dbContext = serviceProvider.GetRequiredService<StoreDbContext>();
        
        try
        {
            var payload = JsonSerializer.Deserialize<JsonElement>(payloadText);
            string? trackingCode = payload.TryGetProperty("OrderCode", out var codeElement) ? codeElement.GetString() : null;
            string? providerStatus = payload.TryGetProperty("Status", out var statusElement) ? statusElement.GetString() : null;
            string? description = payload.TryGetProperty("Description", out var descElement) ? descElement.GetString() : null;

            if (string.IsNullOrEmpty(trackingCode) || string.IsNullOrEmpty(providerStatus))
                return false;

            var shipment = await dbContext.Set<Shipment>()
                .Include(s => s.Order)
                .FirstOrDefaultAsync(s => s.TrackingCode == trackingCode);

            if (shipment == null) return false;

            var mappedStatus = ClothingStore.Helpers.ShipmentStatusMapper.MapGhnStatus(providerStatus);

            var existingEvent = await dbContext.Set<ShipmentEvent>()
                .FirstOrDefaultAsync(e => e.ShipmentId == shipment.ShipmentId && e.Status == mappedStatus);

            if (existingEvent == null)
            {
                var shipmentEvent = new ShipmentEvent
                {
                    ShipmentId = shipment.ShipmentId,
                    Status = mappedStatus,
                    Description = description ?? $"Trạng thái GHN: {providerStatus} (Recovered)",
                    CreatedAt = DateTime.UtcNow,
                    ProviderStatus = providerStatus
                };
                dbContext.Set<ShipmentEvent>().Add(shipmentEvent);

                shipment.Status = mappedStatus;
                shipment.UpdatedAt = DateTime.UtcNow;

                SyncOrderStatus(shipment.Order, mappedStatus);
                
                // Add RowVersion logic will automatically be handled by EF if concurrency conflict happens
                await dbContext.SaveChangesAsync();
            }
            
            return true; // Duplicate or success
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to recover webhook payload");
            return false;
        }
    }

    private void SyncOrderStatus(Order order, string mappedStatus)
    {
        if (mappedStatus == ShipmentStatus.Delivered)
        {
            order.OrderStatus = OrderStatus.Delivered;
            if (order.PaymentMethod == "COD") order.PaymentStatus = "Paid";
        }
        else if (mappedStatus == ShipmentStatus.Returned || mappedStatus == ShipmentStatus.Cancelled)
        {
            order.OrderStatus = OrderStatus.Cancelled;
        }
        else if (mappedStatus == ShipmentStatus.InTransit || mappedStatus == ShipmentStatus.Picking)
        {
            order.OrderStatus = OrderStatus.Shipping;
        }
    }
}
