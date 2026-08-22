using System.Threading.Channels;
using ClothingStore.Models.Entities;

namespace ClothingStore.Services.Alerts
{
    public class WebhookNotificationService : INotificationService
    {
        private readonly Channel<SystemAlert> _alertChannel;

        public WebhookNotificationService(Channel<SystemAlert> alertChannel)
        {
            _alertChannel = alertChannel;
        }

        public async ValueTask EnqueueAlertAsync(SystemAlert alert)
        {
            await _alertChannel.Writer.WriteAsync(alert);
        }
    }
}
