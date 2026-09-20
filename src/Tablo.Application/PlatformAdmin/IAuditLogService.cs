using System;
using System.Threading;
using System.Threading.Tasks;
using Tablo.Domain.Enums;

namespace Tablo.Application.PlatformAdmin
{
    public interface IAuditLogService
    {
        Task RecordEventAsync(AuditAction action, Guid? restaurantId = null, string? reason = null, string? details = null, CancellationToken cancellationToken = default);
        Task<Tablo.Application.Common.Models.PagedResponse<AuditLogResponse>> GetAuditLogsAsync(GetAuditLogsQuery query, CancellationToken cancellationToken = default);
    }
}
