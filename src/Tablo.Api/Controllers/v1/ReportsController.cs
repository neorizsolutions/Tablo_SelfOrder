using System;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tablo.Api.Common;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Reports;
using Tablo.Api.Filters;
using Tablo.Domain.Common;

namespace Tablo.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [Authorize]
    [RequireActiveRestaurant]
    [RequireRestaurantModule(AppModules.Reports)]
    [Route("api/v{version:apiVersion}/reports")]
    public class ReportsController : ApiControllerBase
    {
        private readonly IReportsService _reportsService;

        public ReportsController(IReportsService reportsService)
        {
            _reportsService = reportsService;
        }

        [HttpGet("summary")]
        [RequirePermission("reports.view")]
        public async Task<ActionResult<ApiResponse<ReportsSummaryResponse>>> GetSummary(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate)
        {
            var start = startDate ?? DateTime.UtcNow.AddDays(-7).Date;
            var end = endDate ?? DateTime.UtcNow.Date;

            var result = await _reportsService.GetReportsSummaryAsync(start, end);
            return Ok(ApiResponse<ReportsSummaryResponse>.Success(result, "Reports summary retrieved successfully."));
        }

        [HttpGet("export")]
        [RequirePermission("reports.view")]
        public async Task<IActionResult> Export(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate)
        {
            var start = startDate ?? DateTime.UtcNow.AddDays(-7).Date;
            var end = endDate ?? DateTime.UtcNow.Date;

            var excelBytes = await _reportsService.ExportReportsExcelAsync(start, end);
            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"TABLO_Report_{start:yyyy-MM-dd}_{end:yyyy-MM-dd}.xlsx");
        }
    }
}
