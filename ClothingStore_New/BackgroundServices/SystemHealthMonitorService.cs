using ClothingStore.Data;
using ClothingStore.Models.Entities;
using Microsoft.EntityFrameworkCore;
using ClothingStore.Services.Alerts;

namespace ClothingStore.BackgroundServices;

public class SystemHealthMonitorService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SystemHealthMonitorService> _logger;
    private readonly INotificationService _notificationService;

    public SystemHealthMonitorService(IServiceProvider serviceProvider, ILogger<SystemHealthMonitorService> logger, INotificationService notificationService)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _notificationService = notificationService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await MonitorHealthAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during System Health Monitoring");
            }

            await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
        }
    }

    private async Task MonitorHealthAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
        
        var oneHourAgo = DateTime.UtcNow.AddHours(-1);

        // Webhook Failure Rate
        var totalWebhooks = await dbContext.WebhookAudits.CountAsync(w => w.CreatedAt >= oneHourAgo, stoppingToken);
        var failedWebhooks = await dbContext.WebhookAudits.CountAsync(w => w.CreatedAt >= oneHourAgo && !w.IsSuccess, stoppingToken);
        
        if (totalWebhooks >= 10) // Only alert if there is some traffic
        {
            double webhookFailureRate = (double)failedWebhooks / totalWebhooks;
            if (webhookFailureRate > 0.20)
            {
                await CreateAlertAsync(dbContext, "High Webhook Failure Rate", $"Webhook failure rate in the last hour is {(webhookFailureRate * 100):F2}%", "High");
            }
        }

        // Shipment Creation Failure Rate
        var totalShipments = await dbContext.Shipments.CountAsync(s => s.CreatedAt >= oneHourAgo, stoppingToken);
        var failedShipments = await dbContext.Shipments.CountAsync(s => s.CreatedAt >= oneHourAgo && s.Status == "Creation_Failed", stoppingToken);
        
        if (totalShipments >= 5)
        {
            double shipmentFailureRate = (double)failedShipments / totalShipments;
            if (shipmentFailureRate > 0.20)
            {
                await CreateAlertAsync(dbContext, "High Shipment Creation Failure Rate", $"Shipment creation failure rate in the last hour is {(shipmentFailureRate * 100):F2}%", "High");
            }
        }
    }

    private async Task CreateAlertAsync(StoreDbContext dbContext, string title, string message, string severity)
    {
        // Prevent duplicate spam
        var recentlyAlerted = await dbContext.SystemAlerts
            .AnyAsync(a => a.Title == title && a.CreatedAt >= DateTime.UtcNow.AddHours(-1));
            
        if (recentlyAlerted) return;

        var alert = new SystemAlert
        {
            Title = title,
            Message = message,
            Severity = severity,
            CreatedAt = DateTime.UtcNow,
            IsRead = false
        };
        dbContext.SystemAlerts.Add(alert);
        
        await dbContext.SaveChangesAsync();

        await _notificationService.EnqueueAlertAsync(alert);
    }
}
