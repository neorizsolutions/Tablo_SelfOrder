using System;
using Tablo.Application.Common.Models;

namespace Tablo.Application.PlatformAdmin
{
    public class GetExceptionLogsQuery
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? CorrelationId { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public class ExceptionDetail
    {
        public string ExceptionType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string StackTrace { get; set; } = string.Empty;
        public ExceptionDetail? InnerException { get; set; }
    }

    public class ExceptionLogResponse
    {
        public DateTime TimestampUtc { get; set; }
        public string Level { get; set; } = string.Empty;
        public string? CorrelationId { get; set; }
        public string? HttpMethod { get; set; }
        public string? RequestPath { get; set; }
        public int? StatusCode { get; set; }
        public string? UserId { get; set; }
        public string? Role { get; set; }
        public string? RestaurantId { get; set; }
        public string? ExceptionType { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? TraceId { get; set; }
        public string? Environment { get; set; }
        public ExceptionDetail? ExceptionDetail { get; set; }
    }
}
