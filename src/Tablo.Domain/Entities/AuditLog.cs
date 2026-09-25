using System;
using Tablo.Domain.Common;
using Tablo.Domain.Enums;

namespace Tablo.Domain.Entities
{
    public class AuditLog : BaseEntity
    {
        public Guid ActorUserId { get; set; }
        public string ActorRole { get; set; } = string.Empty;
        public AuditAction Action { get; set; }
        public Guid? RestaurantId { get; set; }
        public DateTime TimestampUtc { get; set; }
        public string? Reason { get; set; }
        public string? Details { get; set; }
        public string? CorrelationId { get; set; }
    }
}
