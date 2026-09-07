using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Stripe;
using Tablo.Application.Payments;
using Tablo.Domain.Entities;
using Tablo.Domain.Exceptions;

namespace Tablo.Infrastructure.Services.Payments
{
    public class StripePaymentProvider : IPaymentProvider
    {
        public string GatewayName => "Stripe";

        public async Task<PaymentIntentResponse> CreatePaymentIntentAsync(Order order, RestaurantSettings settings, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(settings.PaymentApiSecret))
            {
                throw new DomainException("Stripe API Secret is not configured for this restaurant.");
            }

            var client = new StripeClient(settings.PaymentApiSecret);
            var service = new PaymentIntentService(client);

            var options = new PaymentIntentCreateOptions
            {
                Amount = (long)(order.Total * 100), // Stripe expects amounts in smallest currency unit (e.g. cents)
                Currency = settings.Currency.ToLower(),
                Metadata = new Dictionary<string, string>
                {
                    { "OrderId", order.Id.ToString() },
                    { "RestaurantId", order.RestaurantId.ToString() }
                }
            };

            var paymentIntent = await service.CreateAsync(options, cancellationToken: cancellationToken);

            return new PaymentIntentResponse(
                order.Id,
                paymentIntent.Id,
                order.Total,
                settings.Currency,
                GatewayName,
                "Pending" // We pass back the initial state, it could also be paymentIntent.ClientSecret if frontend needs it, but we can pass the ClientSecret in the TransactionId for now or extend the DTO.
            ) { ClientSecret = paymentIntent.ClientSecret };
        }

        public Task<bool> ValidateWebhookSignatureAsync(string payload, IDictionary<string, string> headers, string secret)
        {
            if (!headers.TryGetValue("Stripe-Signature", out var signature))
            {
                return Task.FromResult(false);
            }

            try
            {
                // This will throw if signature is invalid
                EventUtility.ConstructEvent(payload, signature, secret);
                return Task.FromResult(true);
            }
            catch
            {
                return Task.FromResult(false);
            }
        }

        public Task<WebhookEventResult> ParseWebhookEventAsync(string payload)
        {
            var stripeEvent = EventUtility.ParseEvent(payload);

            if (stripeEvent.Type == EventTypes.PaymentIntentSucceeded)
            {
                var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
                return Task.FromResult(new WebhookEventResult(true, paymentIntent!.Id, "Success"));
            }
            else if (stripeEvent.Type == EventTypes.PaymentIntentPaymentFailed)
            {
                var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
                return Task.FromResult(new WebhookEventResult(false, paymentIntent!.Id, "Failed", paymentIntent.LastPaymentError?.Message));
            }

            // Ignored events
            return Task.FromResult(new WebhookEventResult(false, string.Empty, "Ignored"));
        }

        /// <summary>
        /// Stripe uses a different verification flow (client secret + PaymentIntent confirmation).
        /// This method is not applicable to Stripe — use ValidateWebhookSignatureAsync for Stripe webhooks instead.
        /// </summary>
        public Task<bool> VerifyPaymentSignatureAsync(string gatewayOrderId, string gatewayPaymentId, string signature, string apiSecret)
        {
            throw new NotSupportedException("Stripe does not use Razorpay-style client-side payment signature verification. Use webhooks instead.");
        }
    }
}
