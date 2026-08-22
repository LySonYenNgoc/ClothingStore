using ClothingStore.Services.Payment;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ClothingStore.Controllers
{
    [ApiController]
    [Route("api/payment")]
    [EnableRateLimiting("PaymentCallback")]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10 MB limit for webhooks
    public class PaymentWebhookController : ControllerBase
    {
        private readonly IPaymentCallbackService _callbackService;

        public PaymentWebhookController(IPaymentCallbackService callbackService)
        {
            _callbackService = callbackService;
        }

        [HttpGet("vnpay/callback")]
        [HttpPost("vnpay/callback")]
        public async Task<IActionResult> VNPayCallback()
        {
            if (Request.ContentType != null && Request.ContentType.Contains("application/json") && Request.ContentLength == 0)
            {
                return BadRequest("Empty Payload");
            }

            var rawQuery = Request.Method == "POST" && Request.HasFormContentType ? (IEnumerable<KeyValuePair<string, Microsoft.Extensions.Primitives.StringValues>>)Request.Form : Request.Query;
            var query = rawQuery.ToDictionary(k => k.Key, v => v.Value.ToString());
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown IP";
            var userAgent = Request.Headers["User-Agent"].ToString();

            bool result = await _callbackService.ProcessCallbackAsync("VNPay", query, ipAddress, userAgent);

            if (result)
            {
                return Ok(new { RspCode = "00", Message = "Confirm Success" }); // VNPay expects standard JSON response for IPN
            }
            
            return BadRequest(new { RspCode = "99", Message = "Confirm Failed" });
        }

        [HttpPost("momo/callback")]
        [HttpGet("momo/callback")]
        public async Task<IActionResult> MomoCallback()
        {
            if (Request.ContentType != null && Request.ContentType.Contains("application/json") && Request.ContentLength == 0)
            {
                return BadRequest("Empty Payload");
            }

            var rawQuery = Request.Method == "POST" && Request.HasFormContentType ? (IEnumerable<KeyValuePair<string, Microsoft.Extensions.Primitives.StringValues>>)Request.Form : Request.Query;
            var query = rawQuery.ToDictionary(k => k.Key, v => v.Value.ToString());
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown IP";
            var userAgent = Request.Headers["User-Agent"].ToString();

            bool result = await _callbackService.ProcessCallbackAsync("Momo", query, ipAddress, userAgent);

            if (result)
            {
                return Ok(new { message = "Success" });
            }

            return BadRequest(new { message = "Failed" });
        }
    }
}
