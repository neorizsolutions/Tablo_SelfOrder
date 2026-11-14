using System.Threading;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tablo.Api.Common;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Restaurants;

using Tablo.Api.Filters;

namespace Tablo.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [Authorize]
    [RequireActiveRestaurant]
    public class SettingsController : ApiControllerBase
    {
        private readonly IRestaurantService _restaurantService;

        public SettingsController(IRestaurantService restaurantService)
        {
            _restaurantService = restaurantService;
        }

        [HttpGet]
        [RequirePermission("settings.manage")]
        public async Task<ActionResult<ApiResponse<RestaurantSettingsResponse>>> GetSettings()
        {
            var response = await _restaurantService.GetSettingsAsync();
            return Ok(ApiResponse<RestaurantSettingsResponse>.Success(response, "Restaurant settings retrieved successfully."));
        }

        public record SetOrderingStatusRequest(bool Enabled);

        [HttpPut("ordering-status")]
        [RequirePermission("settings.manage")]
        [RequireRestaurantModule(Tablo.Domain.Common.AppModules.OnlineOrdering)]
        public async Task<ActionResult<ApiResponse<bool>>> SetOrderingStatus(
            [FromBody] SetOrderingStatusRequest request, CancellationToken cancellationToken)
        {
            var enabled = await _restaurantService.SetOrderingEnabledAsync(request.Enabled, cancellationToken);
            return Ok(ApiResponse<bool>.Success(enabled, "Online ordering status updated."));
        }

        [HttpPut]
        [RequirePermission("settings.manage")]
        public async Task<ActionResult<ApiResponse<RestaurantSettingsResponse>>> UpdateSettings([FromBody] UpdateRestaurantSettingsRequest request)
        {
            var response = await _restaurantService.UpdateSettingsAsync(request);
            return Ok(ApiResponse<RestaurantSettingsResponse>.Success(response, "Restaurant settings updated successfully."));
        }
    }
}
