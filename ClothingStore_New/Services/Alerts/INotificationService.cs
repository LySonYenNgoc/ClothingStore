using ClothingStore.Models.Entities;

namespace ClothingStore.Services.Alerts
{
    public interface INotificationService
    {
        ValueTask EnqueueAlertAsync(SystemAlert alert);
    }
}
