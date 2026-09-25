using System;
using System.Collections.Generic;
using Tablo.Application.Common.Models;

namespace Tablo.Application.PlatformAdmin
{
    public class GetAuditLogsQuery
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public Guid? RestaurantId { get; set; }
        public int? Action { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? CorrelationId { get; set; }
    }

    public class AuditLogResponse
    {
        public Guid Id { get; set; }
        public Guid ActorUserId { get; set; }
        public string ActorRole { get; set; } = string.Empty;
        public int Action { get; set; }
        public string ActionName { get; set; } = string.Empty;
        public Guid? RestaurantId { get; set; }
        public string? RestaurantName { get; set; }
        public DateTime TimestampUtc { get; set; }
        public string? Reason { get; set; }
        public string? Details { get; set; }
        public string? CorrelationId { get; set; }
    }
}
