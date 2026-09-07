using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Tablo.Application.Payments;

namespace Tablo.Application.Common.Interfaces
{
    public interface IPaymentService
    {
        Task<PaymentIntentResponse> CreatePaymentIntentAsync(Guid orderId, string gatewayName, CancellationToken cancellationToken = default);
        Task ProcessWebhookAsync(string gateway, string rawPayload, IDictionary<string, string> headers, CancellationToken cancellationToken = default);

        /// <summary>
        /// Server-side verification of the payment signature returned by the Razorpay checkout SDK.
        /// Must be called after the browser checkout completes, before marking the order as Paid.
        /// </summary>
        Task<VerifyPaymentResponse> VerifyPaymentAsync(VerifyPaymentRequest request, CancellationToken cancellationToken = default);
    }
}
