using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace ClothingStore.Services.Payment
{
    public class MomoValidator : IPaymentGatewayValidator
    {
        private readonly string _secretKey;

        public string ProviderName => "Momo";

        public MomoValidator(IConfiguration configuration)
        {
            _secretKey = configuration["PaymentGateways:Momo:SecretKey"] ?? "MOCK_MOMO_SECRET_KEY_FOR_TESTING_123";
        }

        public Task<bool> VerifySignatureAsync(IDictionary<string, string> query)
        {
            // Momo typically uses body payload for webhook, but also query string for redirect
            if (!query.TryGetValue("signature", out var signatureValue)) return Task.FromResult(false);
            string signature = signatureValue ?? "";
            if (string.IsNullOrEmpty(signature)) return Task.FromResult(false);

            string partnerCode = query.TryGetValue("partnerCode", out var _pc) ? _pc ?? "" : "";
            string orderId = query.TryGetValue("orderId", out var _oi) ? _oi ?? "" : "";
            string requestId = query.TryGetValue("requestId", out var _ri) ? _ri ?? "" : "";
            string amount = query.TryGetValue("amount", out var _am) ? _am ?? "" : "";
            string orderInfo = query.TryGetValue("orderInfo", out var _oinf) ? _oinf ?? "" : "";
            string orderType = query.TryGetValue("orderType", out var _ot) ? _ot ?? "" : "";
            string transId = query.TryGetValue("transId", out var _ti) ? _ti ?? "" : "";
            string resultCode = query.TryGetValue("resultCode", out var _rc) ? _rc ?? "" : "";
            string message = query.TryGetValue("message", out var _msg) ? _msg ?? "" : "";
            string payType = query.TryGetValue("payType", out var _pt) ? _pt ?? "" : "";
            string responseTime = query.TryGetValue("responseTime", out var _rt) ? _rt ?? "" : "";
            string extraData = query.TryGetValue("extraData", out var _ed) ? _ed ?? "" : "";

            string rawHash = $"amount={amount}&extraData={extraData}&message={message}&orderId={orderId}&orderInfo={orderInfo}&orderType={orderType}&partnerCode={partnerCode}&payType={payType}&requestId={requestId}&responseTime={responseTime}&resultCode={resultCode}&transId={transId}";
            string expectedSignature = HmacSHA256(_secretKey, rawHash);

            byte[] signatureBytes = Encoding.UTF8.GetBytes(signature.ToLowerInvariant());
            byte[] expectedBytes = Encoding.UTF8.GetBytes(expectedSignature.ToLowerInvariant());

            return Task.FromResult(signatureBytes.Length == expectedBytes.Length && 
                                   CryptographicOperations.FixedTimeEquals(signatureBytes, expectedBytes));
        }

        public Task<bool> VerifySignatureAsync(string payload, string signature)
        {
            // For Momo IPN
            return Task.FromResult(false); // To be fully implemented if using raw body IPN instead of query string
        }

        public string GetEventId(IDictionary<string, string> query) => query.TryGetValue("transId", out var v) ? v : "";

        public string GetProviderTransactionId(IDictionary<string, string> query) => query.TryGetValue("transId", out var v) ? v : "";

        public int GetOrderId(IDictionary<string, string> query)
        {
            if (query.TryGetValue("orderId", out var orderIdStr))
            {
                if (orderIdStr.StartsWith("ORDER_")) orderIdStr = orderIdStr.Substring(6);
                if (int.TryParse(orderIdStr, out int orderId)) return orderId;
            }
            return 0;
        }

        public decimal GetAmount(IDictionary<string, string> query)
        {
            if (query.TryGetValue("amount", out var amountStr) && decimal.TryParse(amountStr, out decimal amount))
            {
                return amount; 
            }
            return 0;
        }

        public bool IsSuccess(IDictionary<string, string> query)
        {
            return query.TryGetValue("resultCode", out var code) && code == "0";
        }

        private string HmacSHA256(string key, string inputData)
        {
            var hash = new StringBuilder();
            byte[] keyBytes = Encoding.UTF8.GetBytes(key);
            byte[] inputBytes = Encoding.UTF8.GetBytes(inputData);
            using (var hmac = new HMACSHA256(keyBytes))
            {
                byte[] hashValue = hmac.ComputeHash(inputBytes);
                foreach (var theByte in hashValue)
                {
                    hash.Append(theByte.ToString("x2"));
                }
            }
            return hash.ToString();
        }
    }
}
