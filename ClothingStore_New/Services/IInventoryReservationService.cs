using ClothingStore.Models.Entities;

namespace ClothingStore.Services;

public interface IInventoryReservationService
{
    Task<bool> ReserveInventoryAsync(int orderId, List<CartItem> items);
    Task CommitInventoryAsync(int orderId);
    Task ReleaseInventoryAsync(int orderId);
    Task RestoreInventoryAsync(int orderId, string reason);
}
