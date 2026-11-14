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
    [AllowAnonymous]
    [Route("api/v{version:apiVersion}/public/plans")]
    public class PublicPlansController : ApiControllerBase
    {
        private readonly IPlatformAdminService _platformAdminService;

        public PublicPlansController(IPlatformAdminService platformAdminService)
        {
            _platformAdminService = platformAdminService;
        }

        /// <summary>
        /// Retrieves published, active subscription plans with public marketing details.
        /// Excludes unpublished internal plans and private tenant assignments.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<PublicPlanResponse>>>> GetPublicPlans()
        {
            var plans = await _platformAdminService.GetPublicPlansAsync();
            return Ok(ApiResponse<IReadOnlyList<PublicPlanResponse>>.Success(plans, "Public plans retrieved successfully."));
        }
    }
}

