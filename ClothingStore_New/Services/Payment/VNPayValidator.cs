using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Linq;
using System;

namespace ClothingStore.Services.Payment
{
    public class VNPayValidator : IPaymentGatewayValidator
    {
        private readonly string _hashSecret;

        public string ProviderName => "VNPay";

        public VNPayValidator(IConfiguration configuration)
        {
            _hashSecret = configuration["PaymentGateways:VNPay:HashSecret"] ?? "MOCK_VNPAY_SECRET_KEY_FOR_TESTING_123";
        }

        public Task<bool> VerifySignatureAsync(IDictionary<string, string> query)
        {
            if (!query.TryGetValue("vnp_SecureHash", out var vnpSecureHashValue)) return Task.FromResult(false);
            string vnp_SecureHash = vnpSecureHashValue ?? "";
            if (string.IsNullOrEmpty(vnp_SecureHash)) return Task.FromResult(false);

            var sortedKeys = query.Keys
                .Where(k => k.StartsWith("vnp_") && k != "vnp_SecureHash" && k != "vnp_SecureHashType")
                .OrderBy(k => k)
                .ToList();

            var data = new StringBuilder();
            foreach (var key in sortedKeys)
            {
                var value = query[key].ToString();
                if (!string.IsNullOrEmpty(value))
                {
                    data.Append($"{key}={Uri.EscapeDataString(value)}&");
                }
            }

            if (data.Length > 0)
                data.Remove(data.Length - 1, 1);

            string signValue = HmacSHA512(_hashSecret, data.ToString());
            
            byte[] signatureBytes = Encoding.UTF8.GetBytes(vnp_SecureHash.ToLowerInvariant());
            byte[] expectedBytes = Encoding.UTF8.GetBytes(signValue.ToLowerInvariant());

            return Task.FromResult(signatureBytes.Length == expectedBytes.Length && 
                                   CryptographicOperations.FixedTimeEquals(signatureBytes, expectedBytes));
        }

        public Task<bool> VerifySignatureAsync(string payload, string signature)
        {
            throw new System.NotImplementedException("VNPay primarily uses GET redirects with QueryStrings.");
        }

        public string GetEventId(IDictionary<string, string> query) => query.TryGetValue("vnp_TransactionNo", out var v) ? v : "";

        public string GetProviderTransactionId(IDictionary<string, string> query) => query.TryGetValue("vnp_TransactionNo", out var v) ? v : "";

        public int GetOrderId(IDictionary<string, string> query)
        {
            if (query.TryGetValue("vnp_TxnRef", out var txnRef) && int.TryParse(txnRef, out int orderId)) return orderId;
            return 0;
        }

        public decimal GetAmount(IDictionary<string, string> query)
        {
            if (query.TryGetValue("vnp_Amount", out var amountStr) && decimal.TryParse(amountStr, out decimal amount))
            {
                return amount / 100m; // VNPay returns amount * 100
            }
            return 0;
        }

        public bool IsSuccess(IDictionary<string, string> query)
        {
            return query.TryGetValue("vnp_ResponseCode", out var code) && code == "00";
        }

        private string HmacSHA512(string key, string inputData)
        {
            var hash = new StringBuilder();
            byte[] keyBytes = Encoding.UTF8.GetBytes(key);
            byte[] inputBytes = Encoding.UTF8.GetBytes(inputData);
            using (var hmac = new HMACSHA512(keyBytes))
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
