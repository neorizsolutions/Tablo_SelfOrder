using System;
using Tablo.Domain.Common;

namespace Tablo.Domain.Entities;

public class SupportMessage : BaseEntity
{
    public Guid RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    public Guid SenderId { get; set; }
    public Employee Sender { get; set; } = null!;
    public string SenderName { get; set; } = string.Empty;
    public bool FromSupport { get; set; }
    public string Body { get; set; } = string.Empty;
    public bool EmailNotificationPending { get; set; }
    public string EmailRestaurantName { get; set; } = "";
    public int EmailNotificationAttempts { get; set; }
    public DateTime? EmailNotificationFirstAttemptUtc { get; set; }
    public DateTime? EmailNotificationNextAttemptUtc { get; set; }
    public DateTime? EmailNotificationSentUtc { get; set; }
    public string? EmailNotificationStatus { get; set; }
    public DateTime? ReadAtUtc { get; set; }
    public Guid ClientMessageId { get; set; }
}
