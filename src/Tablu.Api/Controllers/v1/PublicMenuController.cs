using System;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tablu.Api.Common;
using Tablu.Application.Common.Interfaces;
using Tablu.Application.Menu;

namespace Tablu.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [AllowAnonymous]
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
