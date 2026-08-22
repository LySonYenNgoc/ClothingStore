using ClothingStore.Models.Entities;
using ClothingStore.Repositories;
using Microsoft.EntityFrameworkCore;
using ClothingStore.Data;
using Microsoft.Extensions.Configuration;

namespace ClothingStore.Services.Shipping;

public interface IShipmentService
{
    Task<(bool Success, string? ErrorMessage)> CreateShipmentAsync(int orderId, ShipmentOptions? options = null);
    Task CancelShipmentForOrderAsync(int orderId, int? adminId = null);
}

public class ShipmentService(
    StoreDbContext dbContext,
    IEnumerable<IShippingProvider> shippingProviders,
    IConfiguration configuration,
    ILogger<ShipmentService> logger) : IShipmentService
{
    public async Task<(bool Success, string? ErrorMessage)> CreateShipmentAsync(int orderId, ShipmentOptions? options = null)
    {
        var order = await dbContext.Orders
            .Include(o => o.OrderDetails)
            .FirstOrDefaultAsync(o => o.OrderID == orderId);

        if (order == null) return (false, "Order not found");
        
        if (order.PaymentMethod != "COD" && order.PaymentStatus != "Paid")
        {
            logger.LogWarning("Blocked creating shipment for Unpaid non-COD order {OrderId}", orderId);
            return (false, "Đơn hàng phải được thanh toán trước khi tạo vận đơn GHN.");
        }

        if (order.TrackingNumber != null)
        {
            var existingShipment = await dbContext.Set<Shipment>().FirstOrDefaultAsync(s => s.OrderId == orderId);
            if (existingShipment == null || (existingShipment.Status != ShipmentStatus.Cancelled && existingShipment.Status != ShipmentStatus.Failed))
            {
                logger.LogWarning("Order {OrderId} already has a TrackingNumber: {TrackingNumber}", orderId, order.TrackingNumber);
                return (false, "Đơn hàng đã có mã vận đơn");
            }
        }

        // Fetch ShippingProvider
        var provider = shippingProviders.FirstOrDefault(p => p.ProviderCode == "GHN");
        if (provider == null)
            return (false, "Shipping provider not found");

        var dbProvider = await dbContext.Set<ShippingProvider>().FirstOrDefaultAsync(p => p.ProviderCode == "GHN");
        if (dbProvider == null)
            return (false, "Shipping provider configuration missing");

        // Get address details
        ShippingAddress? address = null;
        if (order.ShippingAddressId.HasValue)
        {
            address = await dbContext.ShippingAddresses
                .FirstOrDefaultAsync(a => a.AddressID == order.ShippingAddressId.Value);
        }

        if (address == null)
        {
            // Fallback to Order snapshot string fields but this lacks IDs which GHN needs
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
            // Attempt to look up the IDs from DB based on names to satisfy GHN requirements
            var province = await dbContext.Set<ClothingStore.Models.Entities.Province>()
                                          .FirstOrDefaultAsync(p => p.Name == order.ShippingProvince);
            if (province != null)
            {
                address.ProvinceId = province.ProvinceId;
                var district = await dbContext.Set<ClothingStore.Models.Entities.District>()
                                              .FirstOrDefaultAsync(d => d.ProvinceId == province.ProvinceId && d.Name == order.ShippingDistrict);
                if (district != null)
                {
                    address.DistrictId = district.DistrictId;
                    var ward = await dbContext.Set<ClothingStore.Models.Entities.Ward>()
                                              .FirstOrDefaultAsync(w => w.DistrictId == district.DistrictId && w.Name == order.ShippingWard);
                    if (ward != null)
                    {
                        address.WardId = ward.WardId;
                    }
                }
            }
        }
        
        // Ensure shipment record exists or create new one
        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        try
        {
            var shipment = await dbContext.Set<Shipment>().FirstOrDefaultAsync(s => s.OrderId == orderId);
            
            if (shipment != null && shipment.TrackingCode != null && shipment.Status != ShipmentStatus.Cancelled && shipment.Status != ShipmentStatus.Failed)
            {
                logger.LogWarning("Shipment for Order {OrderId} already has a TrackingCode: {TrackingCode}", orderId, shipment.TrackingCode);
                await transaction.CommitAsync();
                return (false, "Vận đơn đã tồn tại trên hệ thống");
            }

            int maxRetry = configuration.GetValue<int>("ShipmentSettings:MaxRetryCount", 5);
            if (shipment != null && shipment.RetryCount >= maxRetry)
            {
                logger.LogWarning("Shipment for Order {OrderId} has exceeded max retry count ({MaxRetry})", orderId, maxRetry);
                await transaction.CommitAsync();
                return (false, $"Vượt quá số lần thử lại tối đa ({maxRetry} lần). Cần xử lý thủ công.");
            }

            if (shipment != null && shipment.Status == ShipmentStatus.Pending)
            {
                await transaction.CommitAsync();
                return (false, "Đang xử lý tạo vận đơn, vui lòng chờ trong giây lát.");
            }

            if (shipment == null)
            {
                shipment = new Shipment
                {
                    OrderId = order.OrderID,
                    ShippingProviderId = dbProvider.ShippingProviderId,
                    Status = ShipmentStatus.Pending,
                    RetryCount = 0
                };
                dbContext.Set<Shipment>().Add(shipment);
            }
            else
            {
                shipment.Status = ShipmentStatus.Pending;
                shipment.TrackingCode = null; // Clear old tracking code
            }

            shipment.LastAttemptAt = DateTime.UtcNow;
            shipment.RetryCount++;
            await dbContext.SaveChangesAsync();
            
            var outbox = new ClothingStore.Models.Entities.ShipmentOutbox
            {
                OrderId = order.OrderID,
                ShipmentId = shipment.ShipmentId,
                Provider = "GHN",
                Payload = options != null ? System.Text.Json.JsonSerializer.Serialize(options) : "{}",
                Status = "Pending",
                RetryCount = 0,
                CreatedAt = DateTime.UtcNow
            };
            dbContext.Set<ClothingStore.Models.Entities.ShipmentOutbox>().Add(outbox);
            await dbContext.SaveChangesAsync();
            
            await transaction.CommitAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating shipment outbox for order {OrderId}", orderId);
            return (false, "Lỗi hệ thống khi tạo vận đơn");
        }
    }

    public async Task CancelShipmentForOrderAsync(int orderId, int? adminId = null)
    {
        var shipment = await dbContext.Set<Shipment>()
            .Include(s => s.ShippingProvider)
            .FirstOrDefaultAsync(s => s.OrderId == orderId);

        if (shipment == null || shipment.TrackingCode == null) return;
        if (shipment.ShippingProvider.ProviderCode != "GHN") return;
        if (shipment.Status == ShipmentStatus.Delivered || shipment.Status == ShipmentStatus.Cancelled) return;

        var provider = shippingProviders.FirstOrDefault(p => p.ProviderCode == "GHN");
        if (provider == null) return;

        bool success = await provider.CancelShipmentAsync(shipment.TrackingCode);
        
        string resultMsg = success ? "Success" : "Failed";
        
        // Log to SystemAuditLog
        var auditDetails = success 
            ? $"OrderId = {orderId}\nTrackingCode = {shipment.TrackingCode}\nResult = Success"
            : $"OrderId = {orderId}\nTrackingCode = {shipment.TrackingCode}\nResult = Failed\nReason = Timeout or API Error";
            
        var auditLog = new SystemAuditLog
        {
            Action = "CancelShipment",
            Details = auditDetails,
            CreatedAt = DateTime.UtcNow,
            AdminId = adminId,
            IsSuccess = success,
            ErrorMessage = success ? null : "Failed to cancel shipment via API"
        };
        dbContext.Set<SystemAuditLog>().Add(auditLog);

        if (!success)
        {
            // System Alert for manual reconciliation
            dbContext.Set<SystemAlert>().Add(new SystemAlert
            {
                Severity = "Warning",
                Title = "Shipment Cancel Failed",
                Message = "Unable to cancel shipment on GHN",
                CreatedAt = DateTime.UtcNow,
                IsRead = false
            });
        }
        else
        {
            shipment.Status = ShipmentStatus.Cancelled;
            shipment.UpdatedAt = DateTime.UtcNow;

            dbContext.Set<ShipmentEvent>().Add(new ShipmentEvent
            {
                ShipmentId = shipment.ShipmentId,
                Status = ShipmentStatus.Cancelled,
                Description = "Đã hủy vận đơn thành công qua GHN API",
                CreatedAt = DateTime.UtcNow
            });
        }

        await dbContext.SaveChangesAsync();
    }
}
