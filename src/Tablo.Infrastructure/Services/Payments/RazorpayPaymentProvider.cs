using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Razorpay.Api;
using Tablo.Application.Payments;
using Tablo.Domain.Exceptions;

namespace Tablo.Infrastructure.Services.Payments
{
    public class RazorpayPaymentProvider : IPaymentProvider
    {
        public string GatewayName => "Razorpay";

        public Task<PaymentIntentResponse> CreatePaymentIntentAsync(Domain.Entities.Order order, Domain.Entities.RestaurantSettings settings, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(settings.PaymentApiKey) || 
                string.IsNullOrWhiteSpace(settings.PaymentApiSecret) ||
                !settings.PaymentApiKey.StartsWith("rzp_"))
            {
                throw new DomainException("Razorpay payment gateway requires reconfiguration.");
            }

            var client = new RazorpayClient(settings.PaymentApiKey, settings.PaymentApiSecret);

            Dictionary<string, object> options = new Dictionary<string, object>();
            options.Add("amount", (long)(order.Total * 100)); // amount in smallest currency unit (paise)
            options.Add("currency", settings.Currency.ToUpper());
            options.Add("receipt", order.Id.ToString());
            options.Add("notes", new Dictionary<string, string>
            {
                { "tablo_order_id", order.Id.ToString() },
                { "tablo_order_number", order.OrderNumber }
            });

            var rzpOrder = client.Order.Create(options);
            string razorpayOrderId = rzpOrder["id"].ToString();

            return Task.FromResult(new PaymentIntentResponse(
                order.Id,
                razorpayOrderId,        // TransactionId = Razorpay Order ID
                order.Total,
                settings.Currency,
                GatewayName,
                "Pending"
            )
            {
                // PublicKey = Key ID — safe for the browser (not the secret)
                PublicKey = settings.PaymentApiKey
            });
        }

        /// <summary>
        /// Verifies the Razorpay client-side payment signature.
        /// The signature is HMAC-SHA256 of "{razorpayOrderId}|{razorpayPaymentId}" using the API secret.
        /// See: https://razorpay.com/docs/payments/payment-gateway/web-integration/standard/build-integration/#14-verify-payment-signature
        /// </summary>
        public Task<bool> VerifyPaymentSignatureAsync(string gatewayOrderId, string gatewayPaymentId, string signature, string apiSecret)
        {
            try
            {
                var payload = $"{gatewayOrderId}|{gatewayPaymentId}";
                using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(apiSecret));
                var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
                var computedSignature = Convert.ToHexString(hash).ToLower();
                return Task.FromResult(string.Equals(computedSignature, signature, StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return Task.FromResult(false);
            }
        }

        /// <summary>
        /// Validates the Razorpay webhook signature.
        /// The webhook signature is HMAC-SHA256 of the raw request body using the webhook secret.
        /// </summary>
        public Task<bool> ValidateWebhookSignatureAsync(string payload, IDictionary<string, string> headers, string secret)
        {
            if (!headers.TryGetValue("X-Razorpay-Signature", out var signature))
            {
                return Task.FromResult(false);
            }

            try
            {
                using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
                {
                    var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
                    var computedSignature = Convert.ToHexString(hash).ToLower();
                    return Task.FromResult(string.Equals(computedSignature, signature, StringComparison.OrdinalIgnoreCase));
                }
            }
            catch
            {
                return Task.FromResult(false);
            }
        }

        public Task<WebhookEventResult> ParseWebhookEventAsync(string payload)
        {
            // Parse Razorpay webhook JSON to extract event type and order ID
            try
            {
                var doc = System.Text.Json.JsonDocument.Parse(payload);
                var root = doc.RootElement;
                var evt = root.GetProperty("event").GetString();

                if (evt == "payment.captured" || evt == "order.paid")
                {
                    var orderId = root.GetProperty("payload").GetProperty("payment").GetProperty("entity").GetProperty("order_id").GetString();
                    return Task.FromResult(new WebhookEventResult(true, orderId ?? "", "Success"));
                }
                else if (evt == "payment.failed")
                {
                    var orderId = root.GetProperty("payload").GetProperty("payment").GetProperty("entity").GetProperty("order_id").GetString();
                    var errorDesc = root.GetProperty("payload").GetProperty("payment").GetProperty("entity").GetProperty("error_description").GetString();
                    return Task.FromResult(new WebhookEventResult(false, orderId ?? "", "Failed", errorDesc));
                }

                return Task.FromResult(new WebhookEventResult(false, string.Empty, "Ignored"));
            }
            catch
            {
                return Task.FromResult(new WebhookEventResult(false, string.Empty, "Error Parsing Webhook"));
            }
        }
    }
}
