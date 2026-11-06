using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tablo.Api.Common;
using Tablo.Api.Filters;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Payments;
using Tablo.Domain.Common;

namespace Tablo.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [AllowAnonymous]
    [EnableRateLimiting("PublicEndpoint")]
    [Route("api/v{version:apiVersion}/public/payments")]
    public class PublicPaymentsController : ApiControllerBase
    {
        private readonly IPaymentService _paymentService;

        public PublicPaymentsController(IPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        /// <summary>
        /// Creates a payment intent (Razorpay Order) on the server.
        /// Returns the Razorpay Order ID and publishable Key ID for the browser checkout.
        /// Never returns the API secret.
        /// </summary>
        [HttpPost("intent")]
        [RequireRestaurantModule(AppModules.OnlineOrdering)]
        public async Task<ActionResult<ApiResponse<PaymentIntentResponse>>> CreateIntent([FromBody] CreatePaymentIntentRequest request)
        {
            if (request == null)
            {
                return BadRequest(ApiResponse<PaymentIntentResponse>.Failure("Invalid request body."));
            }

            if (string.IsNullOrWhiteSpace(request.Gateway))
            {
                return BadRequest(ApiResponse<PaymentIntentResponse>.Failure("Gateway name is required."));
            }

            var response = await _paymentService.CreatePaymentIntentAsync(request.OrderId, request.Gateway);
            return Ok(ApiResponse<PaymentIntentResponse>.Success(response, "Payment intent generated successfully."));
        }

        /// <summary>
        /// Server-side verification of the Razorpay payment after checkout completes.
        /// The frontend sends the razorpay_order_id, razorpay_payment_id, and razorpay_signature
        /// received from the Razorpay checkout callback. The server cryptographically verifies these.
        /// Only marks the order as Paid after successful signature verification.
        /// </summary>
        [HttpPost("verify")]
        public async Task<ActionResult<ApiResponse<VerifyPaymentResponse>>> VerifyPayment([FromBody] VerifyPaymentRequest request)
        {
            var response = await _paymentService.VerifyPaymentAsync(request);
            return Ok(ApiResponse<VerifyPaymentResponse>.Success(response, "Payment verified successfully. Order is now paid."));
        }

        /// <summary>
        /// Receives Razorpay webhook events. The raw body must not be modified before signature validation.
        /// </summary>
        [HttpPost("webhook/{gateway}")]
        [EnableRateLimiting("WebhookEndpoint")]
        public async Task<ActionResult<ApiResponse<string>>> ReceiveWebhook(string gateway)
        {
            // Read raw request body to preserve original formatting for signature validation
            string rawPayload;
            using (var reader = new StreamReader(Request.Body))
            {
                rawPayload = await reader.ReadToEndAsync();
            }

            // Gather headers into dictionary
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var header in Request.Headers)
            {
                headers[header.Key] = header.Value.ToString();
            }

            await _paymentService.ProcessWebhookAsync(gateway, rawPayload, headers);
            return Ok(ApiResponse<string>.Success("Webhook processed successfully."));
        }
    }

    public record CreatePaymentIntentRequest(Guid OrderId, string Gateway);
}
