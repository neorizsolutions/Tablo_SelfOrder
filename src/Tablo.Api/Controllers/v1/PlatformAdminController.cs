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
        public async Task<ActionResult<ApiResponse<IEnumerable<PlatformRestaurantResponse>>>> GetRestaurants()
        {
            var response = await _platformAdminService.GetRestaurantsAsync();
            return Ok(ApiResponse<IEnumerable<PlatformRestaurantResponse>>.Success(response, "Restaurants retrieved successfully."));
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

        [HttpGet("dashboard")]
        public async Task<ActionResult<ApiResponse<PlatformDashboardSummary>>> GetDashboardSummary()
        {
            var response = await _platformAdminService.GetDashboardSummaryAsync();
            return Ok(ApiResponse<PlatformDashboardSummary>.Success(response, "Dashboard summary retrieved successfully."));
        }

        [HttpGet("orders")]
        public async Task<ActionResult<ApiResponse<IEnumerable<PlatformOrderResponse>>>> GetOrders()
        {
            var response = await _platformAdminService.GetPlatformOrdersAsync();
            return Ok(ApiResponse<IEnumerable<PlatformOrderResponse>>.Success(response, "Platform orders retrieved successfully."));
        }
    }
}
