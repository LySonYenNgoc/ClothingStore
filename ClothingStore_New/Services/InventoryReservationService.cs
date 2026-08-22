using ClothingStore.Data;
using ClothingStore.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.Services;

public class InventoryReservationService(StoreDbContext dbContext, ILogger<InventoryReservationService> logger) : IInventoryReservationService
{
    public async Task<bool> ReserveInventoryAsync(int orderId, List<CartItem> items)
    {
        // Must be called within a Transaction!
        foreach (var item in items)
        {
            var variantId = item.VariantID;
            var quantity = item.Quantity;

            // Use pessimistic/optimistic concurrency check here. EF Core tracking helps with RowVersion.
            var variant = await dbContext.ProductVariants
                .FirstOrDefaultAsync(v => v.VariantID == variantId);

            if (variant == null || variant.AvailableStock < quantity || !variant.IsActive)
            {
                logger.LogWarning($"ReserveInventoryAsync: Variant {variantId} not found or out of stock.");
                return false;
            }

            // Create Reservation
            var reservation = new InventoryReservation
            {
                OrderId = orderId,
                VariantId = variantId,
                Quantity = quantity,
                ExpiredAt = DateTime.UtcNow.AddMinutes(15),
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            await dbContext.InventoryReservations.AddAsync(reservation);

            // Deduct AvailableStock (by increasing ReservedStock)
            variant.ReservedStock += quantity;

            // Audit Trail
            var audit = new InventoryTransaction
            {
                VariantID = variantId,
                Quantity = quantity,
                TransactionType = InventoryTransactionType.Reservation,
                CreatedAt = DateTime.UtcNow,
                ReferenceID = $"ORD-{orderId}",
                StockAfterTransaction = variant.PhysicalStock
            };

            await dbContext.InventoryTransactions.AddAsync(audit);
        }

        try
        {
            await dbContext.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            logger.LogWarning(ex, "Concurrency exception during ReserveInventoryAsync.");
            return false;
        }
    }

    public async Task CommitInventoryAsync(int orderId)
    {
        var reservations = await dbContext.InventoryReservations
            .Where(r => r.OrderId == orderId && r.Status == "Pending")
            .ToListAsync();

        if (!reservations.Any()) return;

        foreach (var res in reservations)
        {
            var variant = await dbContext.ProductVariants.FindAsync(res.VariantId);
            if (variant != null)
            {
                // Payment Success: Commit reservation
                variant.PhysicalStock -= res.Quantity;
                variant.ReservedStock -= res.Quantity;
                // If variant.PhysicalStock < 0, maybe throw? We trust it here because it was reserved.
                if(variant.PhysicalStock < 0) variant.PhysicalStock = 0; // Guard against negative
                if(variant.ReservedStock < 0) variant.ReservedStock = 0; // Guard against negative
            }

            res.Status = "Committed";

            var audit = new InventoryTransaction
            {
                VariantID = res.VariantId,
                Quantity = -res.Quantity, // Decrement physical stock
                TransactionType = InventoryTransactionType.Commit,
                CreatedAt = DateTime.UtcNow,
                ReferenceID = $"ORD-{orderId}",
                StockAfterTransaction = variant?.PhysicalStock ?? 0
            };
            await dbContext.InventoryTransactions.AddAsync(audit);
        }

        await dbContext.SaveChangesAsync();
    }

    public async Task ReleaseInventoryAsync(int orderId)
    {
        var reservations = await dbContext.InventoryReservations
            .Where(r => r.OrderId == orderId && r.Status == "Pending")
            .ToListAsync();

        if (!reservations.Any()) return;

        foreach (var res in reservations)
        {
            var variant = await dbContext.ProductVariants.FindAsync(res.VariantId);
            if (variant != null)
            {
                variant.ReservedStock -= res.Quantity;
                if(variant.ReservedStock < 0) variant.ReservedStock = 0; // Guard
            }

            res.Status = "Expired";

            var audit = new InventoryTransaction
            {
                VariantID = res.VariantId,
                Quantity = res.Quantity, // Releasing reservation is like + to Available Stock
                TransactionType = InventoryTransactionType.ReservationExpired,
                CreatedAt = DateTime.UtcNow,
                ReferenceID = $"ORD-{orderId}",
                StockAfterTransaction = variant?.PhysicalStock ?? 0
            };
            await dbContext.InventoryTransactions.AddAsync(audit);
        }

        await dbContext.SaveChangesAsync();
    }

    public async Task RestoreInventoryAsync(int orderId, string reason)
    {
        var reservations = await dbContext.InventoryReservations
            .Where(r => r.OrderId == orderId && (r.Status == "Committed" || r.Status == "Pending"))
            .ToListAsync();

        if (!reservations.Any()) return;

        foreach (var res in reservations)
        {
            var variant = await dbContext.ProductVariants.FindAsync(res.VariantId);
            if (variant != null)
            {
                if (res.Status == "Committed")
                {
                    // Restore physical stock
                    variant.PhysicalStock += res.Quantity;
                }
                else if (res.Status == "Pending")
                {
                    // Release reserved stock
                    variant.ReservedStock -= res.Quantity;
                    if(variant.ReservedStock < 0) variant.ReservedStock = 0;
                }
            }

            res.Status = "Restored";

            var audit = new InventoryTransaction
            {
                VariantID = res.VariantId,
                Quantity = res.Quantity, // + returned to Physical/Available Stock
                TransactionType = InventoryTransactionType.CancelRestore,
                CreatedAt = DateTime.UtcNow,
                ReferenceID = $"ORD-{orderId}",
                StockAfterTransaction = variant?.PhysicalStock ?? 0
            };
            await dbContext.InventoryTransactions.AddAsync(audit);
        }

        await dbContext.SaveChangesAsync();
    }
}
