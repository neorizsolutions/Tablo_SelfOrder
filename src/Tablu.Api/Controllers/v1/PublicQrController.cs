using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tablu.Api.Common;
using Tablu.Application.Common.Interfaces;
using Tablu.Application.Tables;

namespace Tablu.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [AllowAnonymous]
    public class PublicQrController : ApiControllerBase
    {
        private readonly ITableService _tableService;

        public PublicQrController(ITableService tableService)
        {
            _tableService = tableService;
        }

        [HttpGet("/api/v1/public/qr/{qrToken}")]
        public async Task<ActionResult<ApiResponse<QrResolutionResponse>>> ResolveQrToken(string qrToken)
        {
            var response = await _tableService.ResolveQrTokenAsync(qrToken);
            return Ok(ApiResponse<QrResolutionResponse>.Success(response, "QR token resolved successfully."));
        }
    }
}
