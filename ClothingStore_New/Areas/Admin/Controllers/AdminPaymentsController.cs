using ClothingStore.BackgroundServices;
using ClothingStore.Data;
using ClothingStore.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using System.Text.Json;

namespace ClothingStore.Areas.Admin.Controllers
{
    [ApiController]
    [Route("api/admin/payments")]
    [Authorize(Roles = "Admin")]
    public class AdminPaymentsController : ControllerBase
    {
        private readonly PaymentReconciliationService _reconciliationService;
        private readonly StoreDbContext _dbContext;

        public AdminPaymentsController(
            PaymentReconciliationService reconciliationService,
            StoreDbContext dbContext)
        {
            _reconciliationService = reconciliationService;
            _dbContext = dbContext;
        }

        [HttpPost("reconcile/{transactionId}")]
        public async Task<IActionResult> Reconcile(int transactionId)
        {
            bool isSuccess = false;
            try
            {
                isSuccess = await _reconciliationService.ReconcileTransactionAsync(transactionId);
                
                // Write manual audit log
                var auditLog = new SystemAuditLog
                {
                    Action = "ManualReconciliation",
                    TargetId = transactionId.ToString(),
                    Details = JsonSerializer.Serialize(new { Result = isSuccess ? "Success" : "Failed", TransactionId = transactionId }),
                    IsSuccess = true,
                    CreatedAt = DateTime.UtcNow,
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    UserAgent = Request.Headers["User-Agent"].ToString()
                };
                
                _dbContext.SystemAuditLogs.Add(auditLog);
                await _dbContext.SaveChangesAsync();

                return Ok(new { success = true, result = isSuccess ? "Success" : "Failed" });
            }
            catch (Exception ex)
            {
                var auditLog = new SystemAuditLog
                {
                    Action = "ManualReconciliation",
                    TargetId = transactionId.ToString(),
                    Details = JsonSerializer.Serialize(new { Result = "Error", ErrorMessage = ex.Message, TransactionId = transactionId }),
                    IsSuccess = false,
                    CreatedAt = DateTime.UtcNow,
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    UserAgent = Request.Headers["User-Agent"].ToString()
                };
                
                _dbContext.SystemAuditLogs.Add(auditLog);
                await _dbContext.SaveChangesAsync();

                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}
