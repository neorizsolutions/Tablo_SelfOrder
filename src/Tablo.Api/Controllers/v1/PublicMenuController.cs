using System;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tablo.Api.Common;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Menu;
using Tablo.Api.Filters;
using Tablo.Domain.Common;

namespace Tablo.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [AllowAnonymous]
    [EnableRateLimiting("PublicEndpoint")]
    [RequireRestaurantModule(AppModules.OnlineOrdering)]
    [Route("api/v{version:apiVersion}/public/menu")]
    public class PublicMenuController : ApiControllerBase
    {
        private readonly IMenuService _menuService;

        public PublicMenuController(IMenuService menuService)
        {
            _menuService = menuService;
        }

        [HttpGet("{qrToken}")]
        public async Task<ActionResult<ApiResponse<PublicMenuResponse>>> GetPublicMenu(string qrToken)
        {
            var response = await _menuService.GetPublicMenuAsync(qrToken);
            return Ok(ApiResponse<PublicMenuResponse>.Success(response, "Public menu resolved successfully."));
        }
    }
}
