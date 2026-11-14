using System;
using Tablo.Domain.Common;
using Tablo.Domain.Enums;

namespace Tablo.Domain.Entities
{
    public class Payment : BaseEntity
    {
        public Guid OrderId { get; set; }
        public Order Order { get; set; } = null!;

        public string TransactionId { get; set; } = string.Empty;
        public string Gateway { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "INR";
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
        public string? RawWebhookData { get; set; }
        public string? FailureReason { get; set; }

        public Guid? CashierId { get; set; }
        public Employee? Cashier { get; set; }

        public decimal? AmountTendered { get; set; }
        public decimal? ChangeGiven { get; set; }
        public DateTime? PaidAtUtc { get; set; }

        public Guid RestaurantId { get; set; }
        public Restaurant Restaurant { get; set; } = null!;
    }
}
