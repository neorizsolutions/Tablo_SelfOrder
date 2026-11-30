using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tablo.Api.Common;
using Tablo.Application.Common.Models;
using Tablo.Application.Support;

namespace Tablo.Api.Controllers.v1;

[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/support")]
public class SupportController(ISupportService support) : ApiControllerBase
{
    [HttpGet("conversations")]
    public async Task<ActionResult<ApiResponse<PagedResponse<SupportConversationResponse>>>> Conversations([FromQuery] PagedRequest request, CancellationToken ct)
        => Ok(ApiResponse<PagedResponse<SupportConversationResponse>>.Success(await support.GetConversationsAsync(request, ct)));

    [HttpGet("messages")]
    public async Task<ActionResult<ApiResponse<PagedResponse<SupportMessageResponse>>>> Messages([FromQuery] Guid? restaurantId, [FromQuery] PagedRequest request, CancellationToken ct)
        => Ok(ApiResponse<PagedResponse<SupportMessageResponse>>.Success(await support.GetMessagesAsync(restaurantId, request, ct)));

    [HttpPost("messages")]
    public async Task<ActionResult<ApiResponse<SupportMessageResponse>>> Send([FromQuery] Guid? restaurantId, [FromBody] SendSupportMessageRequest request, CancellationToken ct)
        => Ok(ApiResponse<SupportMessageResponse>.Success(await support.SendMessageAsync(restaurantId, request, ct)));
}
