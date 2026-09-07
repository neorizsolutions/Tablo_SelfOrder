using System;

namespace Tablo.Application.Payments
{
    /// <summary>
    /// Returned after successful server-side Razorpay payment verification.
    /// Contains enough information for the frontend to render the success page.
    /// Never includes API secrets or webhook secrets.
    /// </summary>
    public record VerifyPaymentResponse(
        Guid OrderId,
        string OrderNumber,
        string PublicOrderToken,
        decimal Amount,
        string Currency,
        string GatewayPaymentId,
        bool IsVerified,
        string? RestaurantName = null
    );
}
