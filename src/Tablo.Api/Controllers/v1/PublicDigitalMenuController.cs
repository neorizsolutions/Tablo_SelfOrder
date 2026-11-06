using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tablo.Api.Common;
using Tablo.Application.DigitalMenu;

namespace Tablo.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [AllowAnonymous]
    [EnableRateLimiting("PublicEndpoint")]
    [Route("api/v{version:apiVersion}/public/digital-menu")]
    public class PublicDigitalMenuController : ApiControllerBase
    {
        private readonly IDigitalMenuService _digitalMenuService;

        public PublicDigitalMenuController(IDigitalMenuService digitalMenuService)
        {
            _digitalMenuService = digitalMenuService;
        }

        [HttpGet("{qrToken}")]
        public async Task<ActionResult<ApiResponse<PublicDigitalMenuResponse>>> GetDigitalMenu(string qrToken)
        {
            var response = await _digitalMenuService.GetPublicDigitalMenuAsync(qrToken);
            return Ok(ApiResponse<PublicDigitalMenuResponse>.Success(response, "Digital menu resolved successfully."));
        }
    }
}

