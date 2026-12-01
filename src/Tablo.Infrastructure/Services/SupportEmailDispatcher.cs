using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Support;

namespace Tablo.Infrastructure.Services;

public class SupportEmailDispatcher(IApplicationDbContext context, ISupportEmailSender sender,
    IOptions<SupportEmailSettings> options, ILogger<SupportEmailDispatcher> logger)
{
    public async Task DispatchAsync(CancellationToken ct = default)
    {
        if (!options.Value.Enabled) return;
        var now = DateTime.UtcNow;
        var ids = await context.SupportMessages.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.EmailNotificationPending
                        && m.ReadAtUtc == null
                        && (m.EmailNotificationNextAttemptUtc == null || m.EmailNotificationNextAttemptUtc <= now))
            .OrderBy(m => m.CreatedUtc).Select(m => m.Id).Take(20).ToListAsync(ct);
        foreach (var id in ids)
        {
            var db = context as DbContext;
            using var transaction = db?.Database.IsRelational() == true ? await db.Database.BeginTransactionAsync(ct) : null;
            if (transaction != null)
                await db!.Database.ExecuteSqlInterpolatedAsync($"UPDATE support_messages SET \"Id\" = \"Id\" WHERE \"Id\" = {id}", ct);
            var message = await context.SupportMessages.IgnoreQueryFilters().SingleAsync(m => m.Id == id, ct);
            if (transaction != null) await db!.Entry(message).ReloadAsync(ct);
            now = DateTime.UtcNow;
            if (!message.EmailNotificationPending || message.ReadAtUtc != null || message.EmailNotificationNextAttemptUtc > now)
            {
                if (message.ReadAtUtc != null && message.EmailNotificationPending)
                {
                    message.EmailNotificationPending = false;
                    message.EmailNotificationStatus = "OpenedBeforeEscalation";
                    await context.SaveChangesAsync(ct);
                    if (transaction != null) await transaction.CommitAsync(ct);
                }
                continue;
            }
            // Never automatically retry outside Resend's 24-hour deduplication window.
            var expired = message.CreatedUtc < now.AddHours(-23);
            message.EmailNotificationFirstAttemptUtc ??= now;
            var result = expired ? new SupportEmailResult(false, false, "RetryWindowExpired")
                : await sender.SendAsync(new(message.Id, message.RestaurantId, message.EmailRestaurantName, message.CreatedUtc), ct);
            message.EmailNotificationAttempts++;
            message.EmailNotificationStatus = result.Status;
            if (result.Accepted)
            {
                message.EmailNotificationPending = false;
                message.EmailNotificationSentUtc = DateTime.UtcNow;
            }
            else if (!result.Retryable || message.EmailNotificationAttempts >= 6)
                message.EmailNotificationPending = false;
            else
                message.EmailNotificationNextAttemptUtc = DateTime.UtcNow.AddMinutes(Math.Pow(2, message.EmailNotificationAttempts - 1));
            await context.SaveChangesAsync(ct);
            if (transaction != null) await transaction.CommitAsync(ct);
            // Log controlled status codes only, never keys, message text, or provider response bodies.
            if (!result.Accepted) logger.LogWarning("Support email {MessageId}: {Status}; pending retry: {Pending}", id, result.Status, message.EmailNotificationPending);
        }
    }
}
