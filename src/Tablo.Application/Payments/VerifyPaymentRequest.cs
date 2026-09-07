using System;

namespace Tablo.Application.Payments
{
    /// <summary>
    /// Request to server-side verify a Razorpay payment after the client-side checkout completes.
    /// The frontend receives razorpay_order_id, razorpay_payment_id, and razorpay_signature
    /// from the Razorpay checkout callback and sends them here for cryptographic verification.
    /// </summary>
    public record VerifyPaymentRequest(
        Guid OrderId,
        string RazorpayOrderId,
        string RazorpayPaymentId,
        string RazorpaySignature
    );
}
