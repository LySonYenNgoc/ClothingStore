using ClothingStore.Data;
using ClothingStore.Models.Entities;
using ClothingStore.Services;
using ClothingStore.Services.Payment;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using ClothingStore.Services.Alerts;

namespace ClothingStore.BackgroundServices
{
    public class PaymentReconciliationService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PaymentReconciliationService> _logger;
        private readonly INotificationService _notificationService;
        private static int _errorCountInLastHour = 0;
        private static DateTime _lastErrorReset = DateTime.UtcNow;

        public PaymentReconciliationService(
            IServiceProvider serviceProvider,
            ILogger<PaymentReconciliationService> logger,
            INotificationService notificationService)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _notificationService = notificationService;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Payment Reconciliation Service started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessPendingTransactionsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in Payment Reconciliation loop.");
                }

                await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
            }
        }

        private async Task ProcessPendingTransactionsAsync(CancellationToken stoppingToken)
        {
            if ((DateTime.UtcNow - _lastErrorReset).TotalHours >= 1)
            {
                _errorCountInLastHour = 0;
                _lastErrorReset = DateTime.UtcNow;
            }

            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
            
            var fifteenMinsAgo = DateTime.UtcNow.AddMinutes(-15);
            var pendingCount = await dbContext.Transactions
                .CountAsync(t => t.Status == "Pending" && t.CreatedAt <= fifteenMinsAgo, stoppingToken);

            if (pendingCount > 100)
            {
                await LogSystemAlertAsync(dbContext, $"High number of pending payments detected: {pendingCount}");
            }

            // Batch Processing to avoid loading all into RAM
            int batchSize = 100;
            int processedCount = 0;

            while (true)
            {
                var transactions = await dbContext.Transactions
                    .Include(t => t.Order)
                    .Where(t => t.Status == "Pending" && t.CreatedAt <= fifteenMinsAgo)
                    .OrderBy(t => t.CreatedAt)
                    .Take(batchSize)
                    .ToListAsync(stoppingToken);

                if (!transactions.Any()) break;

                foreach (var tx in transactions)
                {
                    if (stoppingToken.IsCancellationRequested) break;

                    await ProcessSingleTransactionSafeAsync(tx.Id);
                }

                processedCount += transactions.Count;
            }

            _logger.LogInformation($"Reconciliation completed. Processed {processedCount} pending transactions.");
        }

        public async Task<bool> ReconcileTransactionAsync(int transactionId)
        {
            return await ProcessSingleTransactionSafeAsync(transactionId);
        }

        private async Task<bool> ProcessSingleTransactionSafeAsync(int transactionId)
        {
            // Process each transaction in its own scope to ensure DbContext isolation and prevent 1 error killing the batch
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
            var inventoryService = scope.ServiceProvider.GetRequiredService<IInventoryReservationService>();

            try
            {
                var tx = await dbContext.Transactions
                    .Include(t => t.Order)
                    .FirstOrDefaultAsync(t => t.Id == transactionId);

                if (tx == null || tx.Status != "Pending") return false;
                if (tx.Order.PaymentStatus == "Paid") return false;

                // Mocking Gateway Query. In reality, we call the Gateway's Query API here.
                var providerStatus = MockQueryGatewayAPI(tx);

                if (providerStatus == "Success")
                {
                    using var dbTransaction = await dbContext.Database.BeginTransactionAsync();
                    try
                    {
                        tx.Status = "Success";
                        tx.UpdatedAt = DateTime.UtcNow;
                        tx.Order.PaymentStatus = "Paid";
                        
                        await inventoryService.CommitInventoryAsync(tx.OrderId);
                        
                        var audit = CreateAudit("PaymentReconciliationSuccess", tx.OrderId.ToString(), tx.ProviderTransactionId, "Reconciled to Success");
                        dbContext.SystemAuditLogs.Add(audit);
                        
                        await dbContext.SaveChangesAsync();
                        await dbTransaction.CommitAsync();
                        return true;
                    }
                    catch
                    {
                        await dbTransaction.RollbackAsync();
                        throw;
                    }
                }
                else if (providerStatus == "Failed")
                {
                    using var dbTransaction = await dbContext.Database.BeginTransactionAsync();
                    try
                    {
                        tx.Status = "Failed";
                        tx.UpdatedAt = DateTime.UtcNow;
                        tx.Order.PaymentStatus = "Failed";
                        tx.Order.OrderStatus = "Cancelled";
                        
                        await inventoryService.ReleaseInventoryAsync(tx.OrderId);
                        
                        var audit = CreateAudit("PaymentReconciliationFailure", tx.OrderId.ToString(), tx.ProviderTransactionId, "Reconciled to Failed");
                        dbContext.SystemAuditLogs.Add(audit);
                        
                        await dbContext.SaveChangesAsync();
                        await dbTransaction.CommitAsync();
                        return true;
                    }
                    catch
                    {
                        await dbTransaction.RollbackAsync();
                        throw;
                    }
                }
                // If Unknown, we do nothing and wait for the next run.
                return false;

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to reconcile transaction {transactionId}");
                Interlocked.Increment(ref _errorCountInLastHour);

                // Task Group E: Isolated Audit Logging
                try
                {
                    using var failScope = _serviceProvider.CreateScope();
                    var failDb = failScope.ServiceProvider.GetRequiredService<StoreDbContext>();
                    var errorAudit = CreateAudit("PaymentReconciliationError", transactionId.ToString(), "", ex.Message);
                    errorAudit.IsSuccess = false;
                    failDb.SystemAuditLogs.Add(errorAudit);
                    await failDb.SaveChangesAsync();
                }
                catch (Exception auditEx)
                {
                    _logger.LogCritical(auditEx, "Failed to write isolated failure audit log.");
                }

                if (_errorCountInLastHour > 20) // Simulated Error Rate 
                {
                    await LogSystemAlertAsync(dbContext, $"Gateway Error Rate high. {_errorCountInLastHour} errors in last hour.");
                }

                return false;
            }
        }

        private string MockQueryGatewayAPI(PaymentTransaction tx)
        {
            // Simulate querying the gateway. 
            // In a real scenario, if the transaction is older than 24 hours, it's definitely Failed if not Success.
            if ((DateTime.UtcNow - tx.CreatedAt).TotalHours > 1)
            {
                return "Failed";
            }
            return "Unknown";
        }

        private SystemAuditLog CreateAudit(string action, string targetId, string txId, string details)
        {
            return new SystemAuditLog
            {
                Action = action,
                TargetId = targetId,
                Details = JsonSerializer.Serialize(new { TransactionId = txId, Message = details }),
                IpAddress = "127.0.0.1",
                UserAgent = "System-Reconciliation",
                IsSuccess = true,
                CreatedAt = DateTime.UtcNow
            };
        }

        private async Task LogSystemAlertAsync(StoreDbContext dbContext, string message)
        {
            // Task Group H: Alert Debouncing
            int cooldownMinutes = 30;
            var cooldownTime = DateTime.UtcNow.AddMinutes(-cooldownMinutes);
            bool alertExists = await dbContext.SystemAuditLogs
                .AnyAsync(a => a.Action == "SystemAlert" && a.Details == message && a.CreatedAt >= cooldownTime);

            if (alertExists) return;

            // SystemAlert was requested. Using SystemAuditLog or a specific alert table if it exists.
            // For now, log it as an alert in Audit Log or as _logger.LogCritical if SystemAlert table is not explicitly defined in the provided context
            _logger.LogCritical($"SYSTEM ALERT: {message}");
            
            var alertLog = new SystemAuditLog
            {
                Action = "SystemAlert",
                TargetId = "PaymentReconciliation",
                Details = message,
                IsSuccess = false,
                CreatedAt = DateTime.UtcNow
            };
            dbContext.SystemAuditLogs.Add(alertLog);
            await dbContext.SaveChangesAsync();

            // Dispatch to Notification Service (Slack/Discord)
            await _notificationService.EnqueueAlertAsync(new SystemAlert
            {
                Severity = "High",
                Title = "Payment Reconciliation Alert",
                Message = message,
                CreatedAt = DateTime.UtcNow
            });
        }
    }
}
