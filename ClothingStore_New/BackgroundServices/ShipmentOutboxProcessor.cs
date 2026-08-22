using ClothingStore.Data;
using ClothingStore.Models.Entities;
using ClothingStore.Services.Shipping;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.BackgroundServices;

public class ShipmentOutboxProcessor : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ShipmentOutboxProcessor> _logger;

    public ShipmentOutboxProcessor(IServiceProvider serviceProvider, ILogger<ShipmentOutboxProcessor> logger)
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
                await ProcessOutboxesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing shipment outboxes");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task ProcessOutboxesAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
        var shippingProviders = scope.ServiceProvider.GetRequiredService<IEnumerable<IShippingProvider>>();

        var provider = shippingProviders.FirstOrDefault(p => p.ProviderCode == "GHN");
        if (provider == null) return;

        var outboxes = await dbContext.ShipmentOutboxes
            .Where(o => o.Status == "Pending" && (o.NextAttemptAt == null || o.NextAttemptAt <= DateTime.UtcNow))
            .OrderBy(o => o.CreatedAt)
            .Take(10)
            .ToListAsync(stoppingToken);

        foreach (var outbox in outboxes)
        {
            // Lock outbox to Processing to prevent duplicate calls if DB fails later
            outbox.Status = "Processing";
            await dbContext.SaveChangesAsync(stoppingToken);

            var order = await dbContext.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(d => d.ProductVariant)
                .FirstOrDefaultAsync(o => o.OrderID == outbox.OrderId, stoppingToken);
            
            var shipment = await dbContext.Shipments.FindAsync(new object[] { outbox.ShipmentId }, stoppingToken);

            if (order == null || shipment == null)
            {
                outbox.Status = "Failed";
                outbox.Error = "Order or Shipment not found";
                outbox.ProcessedAt = DateTime.UtcNow;
                await dbContext.SaveChangesAsync(stoppingToken);
                continue;
            }

            ShippingAddress address = null!;
            if (order.ShippingAddressId.HasValue)
            {
                address = await dbContext.Set<ShippingAddress>().FindAsync(new object[] { order.ShippingAddressId.Value }, stoppingToken);
            }
            
            if (address == null)
            {
                address = new ShippingAddress
                {
                    RecipientName = order.ShippingRecipientName,
                    ReceiverPhone = order.ShippingPhone,
                    AddressLine = order.ShippingAddress,
                    Ward = order.ShippingWard,
                    District = order.ShippingDistrict,
                    Province = order.ShippingProvince
                };
            }

            if (address.DistrictId == null || address.WardId == null)
            {
                var province = await dbContext.Set<Province>().FirstOrDefaultAsync(p => p.Name == order.ShippingProvince, stoppingToken);
                if (province != null)
                {
                    address.ProvinceId = province.ProvinceId;
                    var district = await dbContext.Set<District>().FirstOrDefaultAsync(d => d.ProvinceId == province.ProvinceId && d.Name == order.ShippingDistrict, stoppingToken);
                    if (district != null)
                    {
                        address.DistrictId = district.DistrictId;
                        var ward = await dbContext.Set<Ward>().FirstOrDefaultAsync(w => w.DistrictId == district.DistrictId && w.Name == order.ShippingWard, stoppingToken);
                        if (ward != null) address.WardId = ward.WardId;
                    }
                }
            }

            ClothingStore.Services.Shipping.ShipmentOptions? options = null;
            if (!string.IsNullOrEmpty(outbox.Payload) && outbox.Payload != "{}")
            {
                try
                {
                    options = System.Text.Json.JsonSerializer.Deserialize<ClothingStore.Services.Shipping.ShipmentOptions>(outbox.Payload);
                }
                catch { }
            }

            CreateShipmentResult result = null!;
            try
            {
                result = await provider.CreateShipmentAsync(order, order.OrderDetails.ToList(), address, options);
            }
            catch (Exception ex)
            {
                result = new CreateShipmentResult { Success = false, ErrorMessage = ex.Message };
            }

            try
            {
                if (result.Success && !string.IsNullOrEmpty(result.TrackingCode))
                {
                    shipment.TrackingCode = result.TrackingCode;
                    shipment.ProviderReferenceId = result.ProviderReferenceId;
                    shipment.ShippingFee = result.ShippingFee;
                    shipment.Status = "ReadyToPick";
                    shipment.LastError = null;
                    shipment.UpdatedAt = DateTime.UtcNow;

                    order.TrackingNumber = result.TrackingCode;
                    order.OrderStatus = OrderStatus.ReadyToShip;

                    var evt = new ShipmentEvent
                    {
                        ShipmentId = shipment.ShipmentId,
                        Status = "ReadyToPick",
                        ProviderStatus = "ready_to_pick",
                        Description = "Đã tạo vận đơn thành công qua Outbox",
                        CreatedAt = DateTime.UtcNow
                    };
                    dbContext.Set<ShipmentEvent>().Add(evt);

                    outbox.Status = "Processed";
                    outbox.ProcessedAt = DateTime.UtcNow;
                }
                else
                {
                    shipment.LastError = result.ErrorMessage;
                    shipment.Status = "Failed";
                    shipment.UpdatedAt = DateTime.UtcNow;

                    order.OrderStatus = OrderStatus.ShipmentCreationFailed;

                    outbox.RetryCount++;
                    outbox.LastAttemptAt = DateTime.UtcNow;
                    outbox.Error = result.ErrorMessage;
                    
                    if (outbox.RetryCount >= 5)
                    {
                        outbox.Status = "Failed";
                        outbox.ProcessedAt = DateTime.UtcNow;
                    }
                    else
                    {
                        outbox.Status = "Pending";
                        outbox.NextAttemptAt = DateTime.UtcNow.AddMinutes(Math.Pow(2, outbox.RetryCount)); // Exp backoff
                    }
                }

                await dbContext.SaveChangesAsync(stoppingToken);
            }
            catch (Exception dbEx)
            {
                _logger.LogCritical(dbEx, "CRITICAL ERROR: GHN call succeeded/failed but DB SaveChanges failed! Outbox remains in Processing state to prevent duplicate GHN calls. OrderId: {OrderId}", outbox.OrderId);
                
                // Try to save DeadLetter using a fresh context
                using var dlScope = _serviceProvider.CreateScope();
                var dlDb = dlScope.ServiceProvider.GetRequiredService<StoreDbContext>();
                dlDb.SystemAuditLogs.Add(new SystemAuditLog
                {
                    Action = "ShipmentOutboxCriticalError",
                    TargetId = outbox.OrderId.ToString(),
                    IsSuccess = false,
                    ErrorMessage = dbEx.InnerException != null ? dbEx.InnerException.Message : dbEx.Message,
                    CreatedAt = DateTime.UtcNow
                });
                await dlDb.SaveChangesAsync(stoppingToken);
            }
        }
    }
}
