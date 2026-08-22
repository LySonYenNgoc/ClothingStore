using ClothingStore.Data;
using ClothingStore.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.BackgroundServices;

public class InventoryReservationCleanupService(
    IServiceProvider serviceProvider,
    ILogger<InventoryReservationCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("InventoryReservationCleanupService starting...");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupExpiredReservationsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred during InventoryReservation cleanup.");
            }

            // Run every 1 minute
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }

        logger.LogInformation("InventoryReservationCleanupService stopping...");
    }

    private async Task CleanupExpiredReservationsAsync(CancellationToken stoppingToken)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();

        var now = DateTime.UtcNow;
        var expiredReservations = await dbContext.InventoryReservations
            .Where(r => r.Status == "Pending" && r.ExpiredAt < now)
            .ToListAsync(stoppingToken);

        if (!expiredReservations.Any()) return;

        logger.LogInformation("Found {Count} expired reservations to clean up.", expiredReservations.Count);

        foreach (var res in expiredReservations)
        {
            var variant = await dbContext.ProductVariants.FindAsync(new object[] { res.VariantId }, stoppingToken);
            if (variant != null)
            {
                // Release reservation by deducting from ReservedStock
                variant.ReservedStock -= res.Quantity;
                if(variant.ReservedStock < 0) variant.ReservedStock = 0;
            }

            res.Status = "Expired";

            var audit = new InventoryTransaction
            {
                VariantID = res.VariantId,
                Quantity = res.Quantity, // + returned to AvailableStock
                TransactionType = InventoryTransactionType.ReservationExpired,
                CreatedAt = DateTime.UtcNow,
                ReferenceID = $"RES-{res.ReservationId}",
                StockAfterTransaction = variant?.PhysicalStock ?? 0
            };
            await dbContext.InventoryTransactions.AddAsync(audit, stoppingToken);
        }

        await dbContext.SaveChangesAsync(stoppingToken);
        logger.LogInformation("Cleaned up {Count} expired reservations.", expiredReservations.Count);
    }
}
