using ClothingStore.Data;
using ClothingStore.Models.Configurations;
using ClothingStore.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClothingStore.BackgroundServices;

public class MockShipmentLifecycleService(
    IServiceProvider serviceProvider,
    IOptions<ShippingSettings> shippingSettings,
    ILogger<MockShipmentLifecycleService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var interval = shippingSettings.Value.MockLifecycleIntervalSeconds;
            if (interval <= 0) interval = 30; // fallback

            await Task.Delay(TimeSpan.FromSeconds(interval), stoppingToken);

            if (shippingSettings.Value.Mode != "Mock" && shippingSettings.Value.Mode != "GHNSandbox")
            {
                continue; // Only run lifecycle in mock or sandbox modes
            }

            try
            {
                await ProcessLifecycleAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in MockShipmentLifecycleService.");
            }
        }
    }

    private async Task ProcessLifecycleAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
        var webhookGenerator = scope.ServiceProvider.GetRequiredService<ClothingStore.Services.Shipping.MockWebhookGeneratorService>();

        // Find active shipments that belong to GHN provider, but have tracking code MOCK-2026- (for Mock)
        // Or if sandbox, maybe we can progress them too? The prompt says:
        // "Khi Mode = GHNSandbox ... cho phép giả lập Webhook, Tracking, Dead Letter để kiểm thử mà không cần chờ GHN"
        // But GHNSandbox uses REAL tracking codes from GHN. So we progress ANY shipment that is not Delivered/Returned/Cancelled/Failed ?
        // We'll progress them if they are Pending, ReadyToPick, Picking, InTransit.
        var activeShipments = await dbContext.Shipments
            .Include(s => s.ShippingProvider)
            .Where(s => s.Status != ShipmentStatus.Delivered &&
                        s.Status != ShipmentStatus.Returned &&
                        s.Status != ShipmentStatus.Cancelled &&
                        s.Status != ShipmentStatus.Failed &&
                        s.TrackingCode != null)
            .ToListAsync(cancellationToken);

        foreach (var shipment in activeShipments)
        {
            // Skip non-GHN providers if any (though in this system GHN is the main one we mock)
            if (shipment.ShippingProvider.ProviderCode != "GHN") continue;

            string nextStatus = GetNextStatus(shipment.Status);
            if (nextStatus != shipment.Status)
            {
                // Generate webhook
                string providerStatus = GetProviderStatus(nextStatus);
                string description = $"Demo Mock Transition to {nextStatus}";
                await webhookGenerator.SendWebhookAsync(shipment.TrackingCode!, providerStatus, description);
            }
        }
    }

    private string GetNextStatus(string currentStatus)
    {
        return currentStatus switch
        {
            ShipmentStatus.Pending => ShipmentStatus.ReadyToPick,
            ShipmentStatus.ReadyToPick => ShipmentStatus.Picking,
            ShipmentStatus.Picking => ShipmentStatus.InTransit,
            ShipmentStatus.InTransit => ShipmentStatus.Delivered,
            _ => currentStatus
        };
    }

    private string GetProviderStatus(string systemStatus)
    {
        return systemStatus switch
        {
            ShipmentStatus.ReadyToPick => "ready_to_pick",
            ShipmentStatus.Picking => "picking",
            ShipmentStatus.InTransit => "delivering",
            ShipmentStatus.Delivered => "delivered",
            ShipmentStatus.Failed => "delivery_fail",
            ShipmentStatus.Returned => "returned",
            _ => "unknown"
        };
    }
}
