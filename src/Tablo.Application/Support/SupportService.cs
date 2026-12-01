using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Common.Models;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;

namespace Tablo.Application.Support;

public class SupportService(IApplicationDbContext context, ICurrentUser currentUser, IOptions<SupportEmailSettings>? emailSettings = null) : ISupportService
{
    private async Task<Employee> GetActorAsync(CancellationToken ct)
    {
        if (!currentUser.IsAuthenticated || !currentUser.Id.HasValue)
            throw new UnauthorizedAccessException("Sign in to use support.");
        var actor = await context.Employees.IgnoreQueryFilters().AsNoTracking()
            .Include(e => e.Role).Include(e => e.Restaurant)
            .FirstOrDefaultAsync(e => e.Id == currentUser.Id.Value, ct);
        if (actor == null || !actor.IsActive)
            throw new UnauthorizedAccessException("Account access is unavailable.");
        if (!IsSupport(actor) && (!actor.RestaurantId.HasValue || actor.Restaurant == null
            || !actor.Restaurant.IsActive || actor.Restaurant.AccessStatus != AccessStatus.Active))
            throw new UnauthorizedAccessException("An active restaurant account is required.");
        return actor;
    }

    private static bool IsSupport(Employee actor) => actor.RestaurantId == null
        && actor.Role.Name is "PlatformAdmin" or "SupportAgent";

    private async Task<Guid> ResolveRestaurantAsync(Employee actor, Guid? requestedId, CancellationToken ct)
    {
        if (!IsSupport(actor))
        {
            if (requestedId.HasValue && requestedId != actor.RestaurantId)
                throw new UnauthorizedAccessException("You can only access your restaurant's support conversation.");
            return actor.RestaurantId!.Value;
        }
        if (!requestedId.HasValue || !await context.Restaurants.IgnoreQueryFilters()
                .AnyAsync(r => r.Id == requestedId && r.AccessStatus != AccessStatus.Archived, ct))
            throw new DomainException("Select a restaurant to open its conversation.");
        return requestedId.Value;
    }

    public async Task<PagedResponse<SupportConversationResponse>> GetConversationsAsync(PagedRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await GetActorAsync(cancellationToken);
        var query = context.Restaurants.IgnoreQueryFilters().AsNoTracking()
            .Where(r => r.AccessStatus != AccessStatus.Archived);
        if (!IsSupport(actor)) query = query.Where(r => r.Id == actor.RestaurantId);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(r => r.Name.ToLower().Contains(search));
        }
        var total = await query.CountAsync(cancellationToken);
        var conversations = await query.Select(r => new
            {
                RestaurantId = r.Id, RestaurantName = r.Name,
                LastMessage =
                context.SupportMessages.IgnoreQueryFilters().Where(m => m.RestaurantId == r.Id)
                    .OrderByDescending(m => m.CreatedUtc).ThenByDescending(m => m.Id).Select(m => m.Body).FirstOrDefault(),
                UpdatedUtc = context.SupportMessages.IgnoreQueryFilters().Where(m => m.RestaurantId == r.Id).Max(m => (DateTime?)m.CreatedUtc)
            })
            .OrderByDescending(c => c.UpdatedUtc.HasValue).ThenByDescending(c => c.UpdatedUtc).ThenBy(c => c.RestaurantName).ThenBy(c => c.RestaurantId)
            .Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync(cancellationToken);
        return new(conversations.Select(c => new SupportConversationResponse(c.RestaurantId, c.RestaurantName, c.LastMessage, c.UpdatedUtc)), total, request.Page, request.PageSize);
    }

    public async Task<PagedResponse<SupportMessageResponse>> GetMessagesAsync(Guid? restaurantId, PagedRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await GetActorAsync(cancellationToken);
        var id = await ResolveRestaurantAsync(actor, restaurantId, cancellationToken);
        var query = context.SupportMessages.IgnoreQueryFilters().AsNoTracking().Where(m => m.RestaurantId == id);
        var total = await query.CountAsync(cancellationToken);
        var messages = await query.OrderByDescending(m => m.CreatedUtc).ThenByDescending(m => m.Id)
            .Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)
            .Select(m => new SupportMessageResponse(m.Id, m.RestaurantId, m.SenderId, m.SenderName, m.FromSupport, m.Body, m.CreatedUtc))
            .ToListAsync(cancellationToken);
        messages.Reverse();

        if (IsSupport(actor))
        {
            var unread = await context.SupportMessages.IgnoreQueryFilters()
                .Where(m => m.RestaurantId == id && !m.FromSupport && m.ReadAtUtc == null)
                .ToListAsync(cancellationToken);
            if (unread.Count > 0)
            {
                var now = DateTime.UtcNow;
                foreach (var m in unread)
                {
                    m.ReadAtUtc = now;
                    m.EmailNotificationPending = false;
                    m.EmailNotificationStatus = "OpenedBeforeEscalation";
                }
                await context.SaveChangesAsync(cancellationToken);
            }
        }

        return new(messages, total, request.Page, request.PageSize);
    }

    public async Task<SupportMessageResponse> SendMessageAsync(Guid? restaurantId, SendSupportMessageRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await GetActorAsync(cancellationToken);
        var id = await ResolveRestaurantAsync(actor, restaurantId, cancellationToken);
        var body = request?.Body?.Trim();
        if (request == null || request.ClientMessageId == Guid.Empty || string.IsNullOrWhiteSpace(body) || body.Length > 4000)
            throw new DomainException("Enter a message between 1 and 4000 characters and a message identifier.");
        var existing = await FindRetryAsync(actor.Id, request.ClientMessageId, cancellationToken);
        if (existing != null) return ValidateRetry(existing, id, body);
        var message = new SupportMessage
        {
            RestaurantId = id, SenderId = actor.Id, SenderName = actor.Username, FromSupport = IsSupport(actor),
            Body = body, ClientMessageId = request.ClientMessageId,
            EmailNotificationPending = !IsSupport(actor) && emailSettings?.Value.Enabled == true,
            EmailRestaurantName = actor.Restaurant?.Name ?? "Restaurant",
            EmailNotificationNextAttemptUtc = DateTime.UtcNow.AddMinutes(emailSettings?.Value.EscalationMinutes ?? 5)
        };
        await context.SupportMessages.AddAsync(message, cancellationToken);
        try { await context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException)
        {
            // A simultaneous retry may have won the unique sender/message key.
            if (context is DbContext db) db.Entry(message).State = EntityState.Detached;
            existing = await FindRetryAsync(actor.Id, request.ClientMessageId, cancellationToken);
            if (existing == null) throw;
            return ValidateRetry(existing, id, body);
        }
        return Map(message);
    }

    private Task<SupportMessage?> FindRetryAsync(Guid senderId, Guid clientId, CancellationToken ct) => context.SupportMessages
        .IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(m => m.SenderId == senderId && m.ClientMessageId == clientId, ct);

    private static SupportMessageResponse ValidateRetry(SupportMessage existing, Guid restaurantId, string body)
    {
        if (existing.RestaurantId != restaurantId || existing.Body != body)
            throw new DomainException("This message identifier has already been used for different content.");
        return Map(existing);
    }

    private static SupportMessageResponse Map(SupportMessage m) => new(m.Id, m.RestaurantId, m.SenderId, m.SenderName, m.FromSupport, m.Body, m.CreatedUtc);
}
