using ClothingStore.Data;
using ClothingStore.Models.Entities;
using System;
using System.Threading.Tasks;

namespace ClothingStore.Services.Payment
{
    public interface IPaymentUrlService
    {
        Task<string> GenerateVNPayUrlAsync(Order order, string returnUrl, string ipAddress);
        Task<string> GenerateMomoUrlAsync(Order order, string returnUrl, string ipAddress);
    }

    public class PaymentUrlService : IPaymentUrlService
    {
        private readonly StoreDbContext _dbContext;

        public PaymentUrlService(StoreDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<string> GenerateVNPayUrlAsync(Order order, string returnUrl, string ipAddress)
        {
            var paymentTx = await CreatePendingTransactionAsync(order, "VNPay");

            // Mock VNPay URL generation
            string vnpayUrl = $"https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?vnp_Amount={(long)(order.TotalAmount * 100)}&vnp_Command=pay&vnp_CreateDate={DateTime.UtcNow:yyyyMMddHHmmss}&vnp_CurrCode=VND&vnp_IpAddr={ipAddress}&vnp_Locale=vn&vnp_OrderInfo=Thanh toan don hang {order.OrderID}&vnp_OrderType=other&vnp_ReturnUrl={Uri.EscapeDataString(returnUrl)}&vnp_TmnCode=MOCKTMNCODE&vnp_TxnRef={order.OrderID}&vnp_Version=2.1.0";
            
            // In a real implementation, we would append vnp_SecureHash here.
            
            return vnpayUrl;
        }

        public async Task<string> GenerateMomoUrlAsync(Order order, string returnUrl, string ipAddress)
        {
            var paymentTx = await CreatePendingTransactionAsync(order, "Momo");

            // Mock Momo URL generation
            string momoUrl = $"https://test-payment.momo.vn/v2/gateway/api/create?amount={order.TotalAmount}&orderId=ORDER_{order.OrderID}&orderInfo=Thanh toan don hang {order.OrderID}&partnerCode=MOCKPARTNER&redirectUrl={Uri.EscapeDataString(returnUrl)}&requestId={Guid.NewGuid()}";
            
            return momoUrl;
        }

        private async Task<PaymentTransaction> CreatePendingTransactionAsync(Order order, string provider)
        {
            var tx = new PaymentTransaction
            {
                OrderId = order.OrderID,
                Provider = provider,
                ProviderTransactionId = "",
                Amount = order.TotalAmount,
                Currency = "VND",
                Status = "Pending",
                IdempotencyKey = Guid.NewGuid().ToString(),
                RawResponse = "",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _dbContext.Transactions.Add(tx);
            await _dbContext.SaveChangesAsync();

            return tx;
        }
    }
}
