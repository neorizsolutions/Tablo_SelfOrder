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



        public record UpdateRenewalDateRequest(DateOnly RenewalDate);

        [HttpPut("restaurants/{id:guid}/renewal-date")]
        public async Task<ActionResult<ApiResponse<bool>>> UpdateRenewalDate(Guid id, [FromBody] UpdateRenewalDateRequest request)
        {
            await _platformAdminService.SetRenewalDateAsync(id, request.RenewalDate, HttpContext.RequestAborted);
            return Ok(ApiResponse<bool>.Success(true, "Renewal date updated."));
        }

        [HttpPut("restaurants/{id:guid}/owner/status")]
        public async Task<ActionResult<ApiResponse<bool>>> UpdateOwnerStatus(Guid id, [FromBody] UpdateOwnerStatusRequest request)
        {
            await _platformAdminService.UpdateOwnerStatusAsync(id, request);
            return Ok(ApiResponse<bool>.Success(true, "Owner status updated successfully."));
        }

        [HttpDelete("restaurants/{id:guid}")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteRestaurant(Guid id)
        {
            await _platformAdminService.UpdateRestaurantAccessStatusAsync(id, Tablo.Domain.Enums.AccessStatus.Archived, "Deleted by platform admin");
            return Ok(ApiResponse<bool>.Success(true, "Restaurant deleted."));
        }

        [HttpPut("restaurants/{id:guid}/access/block")]
        public async Task<ActionResult<ApiResponse<bool>>> BlockRestaurantAccess(Guid id, [FromBody] UpdateAccessStatusRequest? request = null)
        {
            await _platformAdminService.UpdateRestaurantAccessStatusAsync(id, Tablo.Domain.Enums.AccessStatus.Blocked, request?.Reason);
            return Ok(ApiResponse<bool>.Success(true, "Restaurant access blocked successfully."));
        }

        [HttpPut("restaurants/{id:guid}/access/restore")]
        public async Task<ActionResult<ApiResponse<bool>>> RestoreRestaurantAccess(Guid id, [FromBody] UpdateAccessStatusRequest? request = null)
        {
            await _platformAdminService.UpdateRestaurantAccessStatusAsync(id, Tablo.Domain.Enums.AccessStatus.Active, request?.Reason);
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

        // ── Subscription Plans Management ────────────────────────────────────

        [HttpGet("plans")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<SubscriptionPlanResponse>>>> GetPlans()
        {
            var response = await _platformAdminService.GetPlansAsync();
            return Ok(ApiResponse<IReadOnlyList<SubscriptionPlanResponse>>.Success(response, "Subscription plans retrieved successfully."));
        }

        [HttpGet("plans/{id:guid}")]
        public async Task<ActionResult<ApiResponse<SubscriptionPlanResponse>>> GetPlan(Guid id)
        {
            var response = await _platformAdminService.GetPlanByIdAsync(id);
            return Ok(ApiResponse<SubscriptionPlanResponse>.Success(response, "Subscription plan retrieved successfully."));
        }

        [HttpPost("plans")]
        public async Task<ActionResult<ApiResponse<SubscriptionPlanResponse>>> CreatePlan([FromBody] CreateSubscriptionPlanRequest request)
        {
            var response = await _platformAdminService.CreatePlanAsync(request);
            return Ok(ApiResponse<SubscriptionPlanResponse>.Success(response, "Subscription plan created successfully."));
        }

        [HttpPut("plans/{id:guid}")]
        public async Task<ActionResult<ApiResponse<SubscriptionPlanResponse>>> UpdatePlan(Guid id, [FromBody] UpdateSubscriptionPlanRequest request)
        {
            var response = await _platformAdminService.UpdatePlanAsync(id, request);
            return Ok(ApiResponse<SubscriptionPlanResponse>.Success(response, "Subscription plan updated successfully."));
        }

        [HttpPut("plans/{id:guid}/status")]
        public async Task<ActionResult<ApiResponse<bool>>> TogglePlanStatus(Guid id, [FromBody] bool isActive)
        {
            await _platformAdminService.TogglePlanStatusAsync(id, isActive);
            return Ok(ApiResponse<bool>.Success(true, $"Plan status updated to {(isActive ? "Active" : "Archived")}."));
        }

        [HttpGet("restaurants/{id:guid}/subscription")]
        public async Task<ActionResult<ApiResponse<RestaurantSubscriptionDetailsDto>>> GetRestaurantSubscription(Guid id)
        {
            var response = await _platformAdminService.GetRestaurantSubscriptionAsync(id);
            return Ok(ApiResponse<RestaurantSubscriptionDetailsDto>.Success(response, "Restaurant subscription details retrieved successfully."));
        }

        [HttpPut("restaurants/{id:guid}/subscription")]
        public async Task<ActionResult<ApiResponse<RestaurantSubscriptionDetailsDto>>> AssignRestaurantPlan(Guid id, [FromBody] AssignRestaurantPlanRequest request)
        {
            var response = await _platformAdminService.AssignRestaurantPlanAsync(id, request);
            return Ok(ApiResponse<RestaurantSubscriptionDetailsDto>.Success(response, "Restaurant plan and module overrides updated successfully."));
        }

        [HttpPost("plans/{id:guid}/impact-summary")]
        public async Task<ActionResult<ApiResponse<PlanImpactSummaryResponse>>> GetPlanImpactSummary(Guid id, [FromBody] List<string> proposedModules)
        {
            var response = await _platformAdminService.GetPlanImpactSummaryAsync(id, proposedModules);
            return Ok(ApiResponse<PlanImpactSummaryResponse>.Success(response, "Plan impact summary generated successfully."));
        }

        [HttpPost("plans/{id:guid}/apply-to-restaurants")]
        public async Task<ActionResult<ApiResponse<int>>> ApplyPlanToRestaurants(Guid id)
        {
            var updatedCount = await _platformAdminService.ApplyPlanChangesToAssignedRestaurantsAsync(id);
            return Ok(ApiResponse<int>.Success(updatedCount, $"Plan changes successfully applied to {updatedCount} assigned restaurant(s)."));
        }
    }
}
