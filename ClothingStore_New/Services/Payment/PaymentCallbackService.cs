using ClothingStore.Data;
using ClothingStore.Models.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.Tasks;

namespace ClothingStore.Services.Payment
{
    public interface IPaymentCallbackService
    {
        Task<bool> ProcessCallbackAsync(string providerName, IDictionary<string, string> query, string ipAddress, string userAgent);
    }

    public class PaymentCallbackService : IPaymentCallbackService
    {
        private readonly StoreDbContext _dbContext;
        private readonly IEnumerable<IPaymentGatewayValidator> _validators;
        private readonly IInventoryReservationService _inventoryService;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IMemoryCache _cache;

        public PaymentCallbackService(
            StoreDbContext dbContext,
            IEnumerable<IPaymentGatewayValidator> validators,
            IInventoryReservationService inventoryService,
            IServiceScopeFactory scopeFactory,
            IMemoryCache cache)
        {
            _dbContext = dbContext;
            _validators = validators;
            _inventoryService = inventoryService;
            _scopeFactory = scopeFactory;
            _cache = cache;
        }

        public async Task<bool> ProcessCallbackAsync(string providerName, IDictionary<string, string> query, string ipAddress, string userAgent)
        {
            // STEP 2: Validate Provider
            var validator = _validators.FirstOrDefault(v => v.ProviderName.Equals(providerName, StringComparison.InvariantCultureIgnoreCase));
            if (validator == null)
            {
                await LogAuditAsync("PaymentCallbackRejected", "Unknown", null, "Provider not supported", ipAddress, userAgent, false);
                return false;
            }

            // STEP 1: Validate Signature
            bool isValid = await validator.VerifySignatureAsync(query);
            if (!isValid)
            {
                await LogAuditAsync("PaymentCallbackRejected", "Unknown", null, "Invalid Signature", ipAddress, userAgent, false);
                return false;
            }

            // STEP 3: Validate EventId
            string eventId = validator.GetEventId(query);
            if (string.IsNullOrEmpty(eventId))
            {
                await LogAuditAsync("PaymentCallbackRejected", "Unknown", null, "Missing EventId", ipAddress, userAgent, false);
                return false;
            }

            // STEP 4: Replay Protection
            bool alreadyProcessed = await _dbContext.ProcessedWebhooks.AnyAsync(p => p.Provider == providerName && p.EventId == eventId);
            if (alreadyProcessed)
            {
                string cacheKey = $"DuplicateAudit_{providerName}_{eventId}";
                if (!_cache.TryGetValue(cacheKey, out _))
                {
                    await LogAuditAsync("PaymentReplayAttack", "Unknown", null, $"Duplicate callback ignored. EventId: {eventId}", ipAddress, userAgent, false);
                    _cache.Set(cacheKey, true, TimeSpan.FromMinutes(5));
                }
                return true; // Return 200 OK so provider stops sending
            }

            // STEP 5: Begin Database Transaction
            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                // STEP 6: Validate Order
                int orderId = validator.GetOrderId(query);
                var order = await _dbContext.Orders.FirstOrDefaultAsync(o => o.OrderID == orderId);
                if (order == null)
                {
                    await LogAuditAsync("PaymentCallbackRejected", "Unknown", null, $"Order {orderId} not found", ipAddress, userAgent, false);
                    return false;
                }

                if (order.PaymentStatus == "Paid")
                {
                    string cacheKey = $"DuplicateOrderAudit_{orderId}";
                    if (!_cache.TryGetValue(cacheKey, out _))
                    {
                        await LogAuditAsync("PaymentReplayAttack", orderId.ToString(), null, $"Order already paid. Ignored.", ipAddress, userAgent, false);
                        _cache.Set(cacheKey, true, TimeSpan.FromMinutes(5));
                    }
                    return true;
                }

                // STEP 7: Validate Amount
                decimal callbackAmount = validator.GetAmount(query);
                if (order.TotalAmount != callbackAmount)
                {
                    await LogAuditAsync("PaymentAmountMismatch", orderId.ToString(), null, $"Expected: {order.TotalAmount}, Actual: {callbackAmount}", ipAddress, userAgent, false);
                    return false;
                }

                string providerTransactionId = validator.GetProviderTransactionId(query);
                bool isSuccess = validator.IsSuccess(query);

                // Check for existing PaymentTransaction pending
                var paymentTx = await _dbContext.Transactions.FirstOrDefaultAsync(t => t.OrderId == orderId && t.Status == "Pending");
                if (paymentTx == null)
                {
                    // Additional check: maybe it's not pending but already success/failed?
                    var existingTx = await _dbContext.Transactions.FirstOrDefaultAsync(t => t.OrderId == orderId && t.Status != "Pending");
                    if (existingTx != null)
                    {
                        string cacheKey = $"DuplicateTxAudit_{orderId}";
                        if (!_cache.TryGetValue(cacheKey, out _))
                        {
                            await LogAuditAsync("PaymentReplayAttack", orderId.ToString(), null, $"Transaction already processed. Ignored.", ipAddress, userAgent, false);
                            _cache.Set(cacheKey, true, TimeSpan.FromMinutes(5));
                        }
                        return true;
                    }
                    paymentTx = new PaymentTransaction
                    {
                        OrderId = orderId,
                        Provider = providerName,
                        ProviderTransactionId = providerTransactionId,
                        Amount = callbackAmount,
                        Currency = "VND",
                        Status = isSuccess ? "Success" : "Failed",
                        IdempotencyKey = Guid.NewGuid().ToString(),
                        RawResponse = JsonSerializer.Serialize(query),
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    _dbContext.Transactions.Add(paymentTx);
                }
                else
                {
                    // STEP 8: Update PaymentTransaction
                    paymentTx.ProviderTransactionId = providerTransactionId;
                    paymentTx.Status = isSuccess ? "Success" : "Failed";
                    paymentTx.RawResponse = JsonSerializer.Serialize(query);
                    paymentTx.UpdatedAt = DateTime.UtcNow;
                    _dbContext.Transactions.Update(paymentTx);
                }

                // STEP 9: Update Order
                if (isSuccess)
                {
                    order.PaymentStatus = "Paid";
                }
                else
                {
                    order.PaymentStatus = "Failed";
                    order.OrderStatus = "Cancelled";
                }
                _dbContext.Orders.Update(order);

                // Call save changes before Inventory Service to ensure order state is persisted in transaction
                await _dbContext.SaveChangesAsync();

                // STEP 10: Inventory Action
                if (isSuccess)
                {
                    await _inventoryService.CommitInventoryAsync(orderId);
                }
                else
                {
                    await _inventoryService.ReleaseInventoryAsync(orderId);
                }

                // STEP 11: SystemAuditLog
                string action = isSuccess ? "PaymentSuccess" : "PaymentFailed";
                await LogAuditAsync(action, orderId.ToString(), providerTransactionId, $"Payment {action}", ipAddress, userAgent, true);

                // STEP 12: Insert ProcessedWebhook
                var processedWebhook = new ProcessedWebhook
                {
                    Provider = providerName,
                    EventId = eventId,
                    ProcessedAt = DateTime.UtcNow
                };
                _dbContext.ProcessedWebhooks.Add(processedWebhook);
                await _dbContext.SaveChangesAsync();

                // STEP 13: Commit Transaction
                await transaction.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _dbContext.ChangeTracker.Clear();
                await LogAuditAsync("PaymentCallbackError", "Unknown", null, ex.Message, ipAddress, userAgent, false);
                throw;
            }
        }

        private async Task LogAuditAsync(string action, string targetId, string? transactionId, string details, string? ipAddress, string? userAgent, bool isSuccess)
        {
            var auditLog = new SystemAuditLog
            {
                Action = action,
                TargetId = targetId,
                Details = JsonSerializer.Serialize(new { TransactionId = transactionId, Message = details }),
                IpAddress = ipAddress,
                UserAgent = userAgent,
                IsSuccess = isSuccess,
                CreatedAt = DateTime.UtcNow
            };

            // Task Group E: Isolated Audit Logging
            using var scope = _scopeFactory.CreateScope();
            var auditDb = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
            auditDb.SystemAuditLogs.Add(auditLog);
            await auditDb.SaveChangesAsync();
        }
    }
}
