using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace ClothingStore.Services.Payment
{
    public interface IPaymentGatewayValidator
    {
        string ProviderName { get; }
        
        /// <summary>
        /// Validates the cryptographic signature of the webhook payload.
        /// </summary>
        Task<bool> VerifySignatureAsync(IDictionary<string, string> query);

        /// <summary>
        /// Validates the cryptographic signature of the webhook payload from body if applicable.
        /// </summary>
        Task<bool> VerifySignatureAsync(string payload, string signature);

        /// <summary>
        /// Retrieves the EventId (e.g. vnp_TransactionNo or Momo transId) for idempotency checks.
        /// </summary>
        string GetEventId(IDictionary<string, string> query);
        
        /// <summary>
        /// Retrieves the Provider Transaction Id.
        /// </summary>
        string GetProviderTransactionId(IDictionary<string, string> query);

        /// <summary>
        /// Retrieves the Order Id embedded in the request.
        /// </summary>
        int GetOrderId(IDictionary<string, string> query);

        /// <summary>
        /// Retrieves the actual paid amount from the webhook.
        /// </summary>
        decimal GetAmount(IDictionary<string, string> query);

        /// <summary>
        /// Determines if the transaction is reported as successful by the provider.
        /// </summary>
        bool IsSuccess(IDictionary<string, string> query);
    }
}
