using System;
using System.Threading;
using System.Threading.Tasks;
using Tablo.Application.Common.Models;

namespace Tablo.Application.Support;

public record SupportMessageResponse(Guid Id, Guid RestaurantId, Guid SenderId, string SenderName, bool FromSupport, string Body, DateTime CreatedUtc);
public record SupportConversationResponse(Guid RestaurantId, string RestaurantName, string? LastMessage, DateTime? UpdatedUtc);
public record SendSupportMessageRequest(Guid ClientMessageId, string Body);

public interface ISupportService
{
    Task<PagedResponse<SupportConversationResponse>> GetConversationsAsync(PagedRequest request, CancellationToken cancellationToken = default);
    Task<PagedResponse<SupportMessageResponse>> GetMessagesAsync(Guid? restaurantId, PagedRequest request, CancellationToken cancellationToken = default);
    Task<SupportMessageResponse> SendMessageAsync(Guid? restaurantId, SendSupportMessageRequest request, CancellationToken cancellationToken = default);
}
