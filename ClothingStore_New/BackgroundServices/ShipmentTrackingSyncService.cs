using ClothingStore.Data;
using ClothingStore.Models.Entities;
using ClothingStore.Services.Shipping;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.BackgroundServices;

public class ShipmentTrackingSyncService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ShipmentTrackingSyncService> _logger;
    private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(5);

    public ShipmentTrackingSyncService(IServiceProvider serviceProvider, ILogger<ShipmentTrackingSyncService> logger)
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
                await SyncTrackingAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during Shipment Tracking Sync");
            }

            await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
        }
    }

    private async Task SyncTrackingAsync(CancellationToken stoppingToken)
    {
        int lastProcessedId = 0;
        var statusesToSync = new[] { "ReadyToPick", "Picking", "InTransit" };
        var cutoffTime = DateTime.UtcNow.AddMinutes(-15);

        while (!stoppingToken.IsCancellationRequested)
        {
            List<int> shipmentIdsToSync;
            using (var scope = _serviceProvider.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
                
                // Fetch GHN Provider Id once per iteration (ideally cached, but this is fine for now)
                var ghnProviderId = await dbContext.Set<ClothingStore.Models.Entities.ShippingProvider>()
                    .Where(p => p.ProviderCode == "GHN")
                    .Select(p => p.ShippingProviderId)
                    .FirstOrDefaultAsync(stoppingToken);

                shipmentIdsToSync = await dbContext.Shipments
                    .AsNoTracking()
                    .Where(s => s.ShippingProviderId == ghnProviderId 
                             && statusesToSync.Contains(s.Status)
                             && (s.UpdatedAt == null || s.UpdatedAt < cutoffTime)
                             && s.ShipmentId > lastProcessedId)
                    .OrderBy(s => s.ShipmentId)
                    .Take(100)
                    .Select(s => s.ShipmentId)
                    .ToListAsync(stoppingToken);
            }

            if (!shipmentIdsToSync.Any()) break;

            var tasks = shipmentIdsToSync.Select(async shipmentId => 
            {
                await _semaphore.WaitAsync(stoppingToken);
                try
                {
                    using var innerScope = _serviceProvider.CreateScope();
                    var innerDb = innerScope.ServiceProvider.GetRequiredService<StoreDbContext>();
                    var innerProvider = innerScope.ServiceProvider.GetRequiredService<GhnShippingProvider>();
                    
                    var shipment = await innerDb.Shipments
                        .Include(s => s.Order)
                        .FirstOrDefaultAsync(s => s.ShipmentId == shipmentId, stoppingToken);
                        
                    if (shipment != null)
                    {
                        await ProcessShipmentAsync(shipment, innerProvider, innerDb);
                        await innerDb.SaveChangesAsync(stoppingToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to sync tracking for Shipment {ShipmentId}", shipmentId);
                }
                finally
                {
                    _semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);

            lastProcessedId = shipmentIdsToSync.Last();
        }
    }

    private async Task ProcessShipmentAsync(Shipment shipment, GhnShippingProvider provider, StoreDbContext dbContext)
    {
        if (string.IsNullOrEmpty(shipment.TrackingCode)) return;

        var trackingResult = await provider.GetTrackingAsync(shipment.TrackingCode);
        
        if (trackingResult.Success && !string.IsNullOrEmpty(trackingResult.Status))
        {
            if (shipment.Status != trackingResult.Status)
            {
                shipment.Status = trackingResult.Status;
                shipment.Events.Add(new ShipmentEvent
                {
                    Status = trackingResult.Status,
                    ProviderStatus = trackingResult.ProviderStatus,
                    Description = "Status synchronized from GHN API",
                    CreatedAt = DateTime.UtcNow
                });
                
                if (trackingResult.Status == "Delivered")
                {
                    shipment.Order.OrderStatus = "Delivered";
                    if (shipment.Order.PaymentMethod == "COD")
                    {
                        shipment.Order.PaymentStatus = "Paid";
                    }
                }
                else if (trackingResult.Status == "Cancelled" || trackingResult.Status == "Returned")
                {
                    shipment.Order.OrderStatus = "Cancelled";
                }
            }
        }
        
        shipment.UpdatedAt = DateTime.UtcNow;
    }
}
