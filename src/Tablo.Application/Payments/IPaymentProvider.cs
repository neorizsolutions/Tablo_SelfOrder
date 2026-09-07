using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Tablo.Application.Payments
{
    public interface IPaymentProvider
    {
        string GatewayName { get; }
        Task<PaymentIntentResponse> CreatePaymentIntentAsync(Domain.Entities.Order order, Domain.Entities.RestaurantSettings settings, CancellationToken cancellationToken = default);
        Task<bool> ValidateWebhookSignatureAsync(string payload, IDictionary<string, string> headers, string secret);
        Task<WebhookEventResult> ParseWebhookEventAsync(string payload);

        /// <summary>
        /// Verifies the client-side payment signature returned by the payment gateway SDK.
        /// For Razorpay: HMAC-SHA256 of "{razorpayOrderId}|{razorpayPaymentId}" using the API secret.
        /// </summary>
        Task<bool> VerifyPaymentSignatureAsync(string gatewayOrderId, string gatewayPaymentId, string signature, string apiSecret);
    }

    public record WebhookEventResult(
        bool IsSuccess,
        string TransactionId,
        string Status,
        string? ErrorMessage = null
    );
}
