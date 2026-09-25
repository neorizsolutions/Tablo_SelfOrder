using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tablo.Api.Common;
using Tablo.Application.PlatformAdmin;

namespace Tablo.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [Authorize(Roles = "PlatformAdmin")]
    public class PlatformAdminController : ApiControllerBase
    {
        private readonly IPlatformAdminService _platformAdminService;

        public PlatformAdminController(IPlatformAdminService platformAdminService)
        {
            _platformAdminService = platformAdminService;
        }

        [HttpGet("restaurants")]
        public async Task<ActionResult<ApiResponse<Tablo.Application.Common.Models.PagedResponse<PlatformRestaurantResponse>>>> GetRestaurants([FromQuery] GetPlatformRestaurantsQuery query)
        {
            var response = await _platformAdminService.GetRestaurantsAsync(query);
            return Ok(ApiResponse<Tablo.Application.Common.Models.PagedResponse<PlatformRestaurantResponse>>.Success(response, "Restaurants retrieved successfully."));
        }

        [HttpGet("restaurants/{id:guid}")]
        public async Task<ActionResult<ApiResponse<PlatformRestaurantResponse>>> GetRestaurant(Guid id)
        {
            var response = await _platformAdminService.GetRestaurantByIdAsync(id);
            return Ok(ApiResponse<PlatformRestaurantResponse>.Success(response, "Restaurant retrieved successfully."));
        }

        [HttpPost("restaurants")]
        public async Task<ActionResult<ApiResponse<PlatformRestaurantResponse>>> CreateRestaurant([FromBody] CreatePlatformRestaurantRequest request)
        {
            var response = await _platformAdminService.CreateRestaurantAsync(request);
            return Ok(ApiResponse<PlatformRestaurantResponse>.Success(response, "Restaurant created successfully."));
        }

        [HttpPut("restaurants/{id:guid}")]
        public async Task<ActionResult<ApiResponse<PlatformRestaurantResponse>>> UpdateRestaurant(Guid id, [FromBody] UpdatePlatformRestaurantRequest request)
        {
            var response = await _platformAdminService.UpdateRestaurantAsync(id, request);
            return Ok(ApiResponse<PlatformRestaurantResponse>.Success(response, "Restaurant updated successfully."));
        }



        [HttpPut("restaurants/{id:guid}/owner/status")]
        public async Task<ActionResult<ApiResponse<bool>>> UpdateOwnerStatus(Guid id, [FromBody] UpdateOwnerStatusRequest request)
        {
            await _platformAdminService.UpdateOwnerStatusAsync(id, request);
            return Ok(ApiResponse<bool>.Success(true, "Owner status updated successfully."));
        }

        [HttpPut("restaurants/{id:guid}/access/block")]
        public async Task<ActionResult<ApiResponse<bool>>> BlockRestaurantAccess(Guid id)
        {
            await _platformAdminService.UpdateRestaurantAccessStatusAsync(id, Tablo.Domain.Enums.AccessStatus.Blocked);
            return Ok(ApiResponse<bool>.Success(true, "Restaurant access blocked successfully."));
        }

        [HttpPut("restaurants/{id:guid}/access/restore")]
        public async Task<ActionResult<ApiResponse<bool>>> RestoreRestaurantAccess(Guid id)
        {
            await _platformAdminService.UpdateRestaurantAccessStatusAsync(id, Tablo.Domain.Enums.AccessStatus.Active);
            return Ok(ApiResponse<bool>.Success(true, "Restaurant access restored successfully."));
        }

        [HttpGet("dashboard")]
        public async Task<ActionResult<ApiResponse<PlatformDashboardSummary>>> GetDashboardSummary()
        {
            var response = await _platformAdminService.GetDashboardSummaryAsync();
            return Ok(ApiResponse<PlatformDashboardSummary>.Success(response, "Dashboard summary retrieved successfully."));
        }

        [HttpGet("orders")]
        public async Task<ActionResult<ApiResponse<Tablo.Application.Common.Models.PagedResponse<PlatformOrderResponse>>>> GetOrders([FromQuery] GetPlatformOrdersQuery query)
        {
            var response = await _platformAdminService.GetPlatformOrdersAsync(query);
            return Ok(ApiResponse<Tablo.Application.Common.Models.PagedResponse<PlatformOrderResponse>>.Success(response, "Platform orders retrieved successfully."));
        }

        [HttpGet("audit-logs")]
        public async Task<ActionResult<ApiResponse<Tablo.Application.Common.Models.PagedResponse<AuditLogResponse>>>> GetAuditLogs([FromServices] IAuditLogService auditLogService, [FromQuery] GetAuditLogsQuery query)
        {
            var response = await auditLogService.GetAuditLogsAsync(query);
            return Ok(ApiResponse<Tablo.Application.Common.Models.PagedResponse<AuditLogResponse>>.Success(response, "Audit logs retrieved successfully."));
        }

        [HttpGet("exception-logs")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<ApiResponse<Tablo.Application.Common.Models.PagedResponse<ExceptionLogResponse>>>> GetExceptionLogs([FromServices] IExceptionLogService exceptionLogService, [FromQuery] GetExceptionLogsQuery query)
        {
            var response = await exceptionLogService.GetExceptionLogsAsync(query);
            return Ok(ApiResponse<Tablo.Application.Common.Models.PagedResponse<ExceptionLogResponse>>.Success(response, "Exception logs retrieved successfully."));
        }
    }
}
