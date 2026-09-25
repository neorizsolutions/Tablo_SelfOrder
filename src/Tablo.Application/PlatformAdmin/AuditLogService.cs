using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;

namespace Tablo.Application.PlatformAdmin
{
    public class AuditLogService : IAuditLogService
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentUser _currentUser;
        private readonly IDateTime _dateTime;
        private readonly Microsoft.AspNetCore.Http.IHttpContextAccessor _httpContextAccessor;

        public AuditLogService(IApplicationDbContext context, ICurrentUser currentUser, IDateTime dateTime, Microsoft.AspNetCore.Http.IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _currentUser = currentUser;
            _dateTime = dateTime;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task RecordEventAsync(AuditAction action, Guid? restaurantId = null, string? reason = null, string? details = null, CancellationToken cancellationToken = default)
        {
            // We only log if there is an authenticated actor.
            if (!_currentUser.IsAuthenticated || _currentUser.Id == null)
            {
                return;
            }

            string? correlationId = null;
            if (_httpContextAccessor.HttpContext != null)
            {
                if (_httpContextAccessor.HttpContext.Response.Headers.TryGetValue("X-Correlation-ID", out var respCorr))
                {
                    correlationId = respCorr.ToString();
                }
                else if (_httpContextAccessor.HttpContext.Request.Headers.TryGetValue("X-Correlation-ID", out var reqCorr))
                {
                    correlationId = reqCorr.ToString();
                }
            }

            var auditLog = new AuditLog
            {
                ActorUserId = _currentUser.Id.Value,
                ActorRole = _currentUser.Role ?? "Unknown",
                Action = action,
                RestaurantId = restaurantId,
                TimestampUtc = _dateTime.UtcNow,
                Reason = reason,
                Details = details,
                CorrelationId = correlationId
            };

            _context.AuditLogs.Add(auditLog);
            
            // Note: We don't call SaveChangesAsync here. The caller should call SaveChangesAsync 
            // after performing the business logic so that both the business logic and the audit log 
            // are saved in the same transaction. If the caller doesn't use EF Core, they should 
            // ensure the transaction is committed. 
            // However, depending on the architecture, if we want this service to commit, we can.
            // Let's assume the caller saves changes for consistency, or we save it here if they don't.
            // Actually, in typical MediatR handlers or services, they call SaveChanges themselves. 
            // Let's not save here to allow the caller to be transactionally consistent.
        }

        public async Task<Tablo.Application.Common.Models.PagedResponse<AuditLogResponse>> GetAuditLogsAsync(GetAuditLogsQuery query, CancellationToken cancellationToken = default)
        {
            var dbQuery = _context.AuditLogs
                .IgnoreQueryFilters()
                .AsNoTracking();

            if (query.RestaurantId.HasValue)
            {
                dbQuery = dbQuery.Where(a => a.RestaurantId == query.RestaurantId.Value);
            }

            if (query.Action.HasValue)
            {
                dbQuery = dbQuery.Where(a => (int)a.Action == query.Action.Value);
            }

            if (query.StartDate.HasValue)
            {
                dbQuery = dbQuery.Where(a => a.TimestampUtc >= query.StartDate.Value);
            }

            if (query.EndDate.HasValue)
            {
                dbQuery = dbQuery.Where(a => a.TimestampUtc <= query.EndDate.Value);
            }

            if (!string.IsNullOrEmpty(query.CorrelationId))
            {
                dbQuery = dbQuery.Where(a => a.CorrelationId == query.CorrelationId);
            }

            var totalCount = await dbQuery.CountAsync(cancellationToken);

            // Fetch the logs and join with Restaurants for name
            // (We could do a join, but since restaurant names might be needed, we'll fetch them separately or join)
            var logs = await dbQuery
                .OrderByDescending(a => a.TimestampUtc)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            var restaurantIds = logs.Where(l => l.RestaurantId.HasValue).Select(l => l.RestaurantId!.Value).Distinct().ToList();
            var restaurants = await _context.Restaurants
                .IgnoreQueryFilters()
                .Where(r => restaurantIds.Contains(r.Id))
                .Select(r => new { r.Id, r.Name })
                .ToDictionaryAsync(k => k.Id, v => v.Name, cancellationToken);

            var items = logs.Select(l => new AuditLogResponse
            {
                Id = l.Id,
                ActorUserId = l.ActorUserId,
                ActorRole = l.ActorRole,
                Action = (int)l.Action,
                ActionName = l.Action.ToString(),
                RestaurantId = l.RestaurantId,
                RestaurantName = l.RestaurantId.HasValue && restaurants.ContainsKey(l.RestaurantId.Value) ? restaurants[l.RestaurantId.Value] : null,
                TimestampUtc = l.TimestampUtc,
                Reason = l.Reason,
                Details = l.Details,
                CorrelationId = l.CorrelationId
            }).ToList();

            return new Tablo.Application.Common.Models.PagedResponse<AuditLogResponse>(items, totalCount, query.Page, query.PageSize);
        }
    }
}
