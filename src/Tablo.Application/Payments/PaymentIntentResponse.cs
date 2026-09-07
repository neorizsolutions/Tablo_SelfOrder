using System;

namespace Tablo.Application.Payments
{
    public record PaymentIntentResponse(
        Guid OrderId,
        string TransactionId,
        decimal Amount,
        string Currency,
        string Gateway,
        string Status
    )
    {
        /// <summary>Client secret for Stripe-style gateways.</summary>
        public string? ClientSecret { get; init; }

        /// <summary>
        /// Publishable API Key / Key ID — safe to expose to the browser.
        /// For Razorpay: the Key ID (rzp_test_xxx or rzp_live_xxx).
        /// </summary>
        public string? PublicKey { get; init; }

        /// <summary>
        /// The gateway-side order ID. For Razorpay this is the Razorpay Order ID
        /// (e.g. order_xxx) that must be passed to the Razorpay checkout SDK.
        /// Equal to TransactionId for Razorpay.
        /// </summary>
        public string RazorpayOrderId => TransactionId;
    };
}
