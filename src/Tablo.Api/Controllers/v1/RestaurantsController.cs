using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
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
    public class RestaurantsController : ApiControllerBase
    {
        private readonly IRestaurantService _restaurantService;

        public RestaurantsController(IRestaurantService restaurantService)
        {
            _restaurantService = restaurantService;
        }

        [HttpGet("me")]
        [RequirePermission("settings.manage")]
        public async Task<ActionResult<ApiResponse<RestaurantResponse>>> GetProfile()
        {
            var response = await _restaurantService.GetRestaurantProfileAsync();
            return Ok(ApiResponse<RestaurantResponse>.Success(response, "Restaurant profile retrieved successfully."));
        }

        [HttpPut("me")]
        [RequirePermission("settings.manage")]
        public async Task<ActionResult<ApiResponse<RestaurantResponse>>> UpdateProfile([FromBody] UpdateRestaurantRequest request)
        {
            var response = await _restaurantService.UpdateRestaurantProfileAsync(request);
            return Ok(ApiResponse<RestaurantResponse>.Success(response, "Restaurant profile updated successfully."));
        }

        [HttpPost("me/logo")]
        [RequirePermission("settings.manage")]
        public async Task<ActionResult<ApiResponse<RestaurantResponse>>> UploadLogo(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(ApiResponse<RestaurantResponse>.Failure("No file was uploaded."));
            }

            using var stream = file.OpenReadStream();
            var response = await _restaurantService.UploadRestaurantLogoAsync(stream, file.FileName, file.ContentType);
            return Ok(ApiResponse<RestaurantResponse>.Success(response, "Restaurant logo uploaded successfully."));
        }

        [HttpDelete("me/logo")]
        [RequirePermission("settings.manage")]
        public async Task<ActionResult<ApiResponse<RestaurantResponse>>> DeleteLogo()
        {
            var response = await _restaurantService.RemoveRestaurantLogoAsync();
            return Ok(ApiResponse<RestaurantResponse>.Success(response, "Restaurant logo removed successfully."));
        }
    }
}
