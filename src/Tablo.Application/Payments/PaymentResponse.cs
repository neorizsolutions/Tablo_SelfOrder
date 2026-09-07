using System;

namespace Tablo.Application.Payments
{
    public record PaymentResponse(
        Guid Id,
        Guid OrderId,
        string TransactionId,
        string Gateway,
        decimal Amount,
        string Currency,
        string Status,
        string? FailureReason,
        DateTime CreatedAtUtc
    );
}
