using System;
using System.Collections.Generic;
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
    [Authorize]
    public class TablesController : ApiControllerBase
    {
        private readonly ITableService _tableService;

        public TablesController(ITableService tableService)
        {
            _tableService = tableService;
        }

        [HttpGet]
        [RequirePermission("table.view")]
        public async Task<ActionResult<ApiResponse<IEnumerable<TableResponse>>>> GetTables()
        {
            var response = await _tableService.GetTablesAsync();
            return Ok(ApiResponse<IEnumerable<TableResponse>>.Success(response, "Tables retrieved successfully."));
        }

        [HttpGet("{id:guid}")]
        [RequirePermission("table.view")]
        public async Task<ActionResult<ApiResponse<TableResponse>>> GetTable(Guid id)
        {
            var response = await _tableService.GetTableByIdAsync(id);
            return Ok(ApiResponse<TableResponse>.Success(response, "Table retrieved successfully."));
        }

        [HttpPost]
        [RequirePermission("table.create")]
        public async Task<ActionResult<ApiResponse<TableResponse>>> CreateTable([FromBody] CreateTableRequest request)
        {
            var response = await _tableService.CreateTableAsync(request);
            return Ok(ApiResponse<TableResponse>.Success(response, "Table created successfully."));
        }

        [HttpPut("{id:guid}")]
        [RequirePermission("table.update")]
        public async Task<ActionResult<ApiResponse<TableResponse>>> UpdateTable(Guid id, [FromBody] UpdateTableRequest request)
        {
            var response = await _tableService.UpdateTableAsync(id, request);
            return Ok(ApiResponse<TableResponse>.Success(response, "Table updated successfully."));
        }

        [HttpDelete("{id:guid}")]
        [RequirePermission("table.delete")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteTable(Guid id)
        {
            await _tableService.DeleteTableAsync(id);
            return Ok(ApiResponse<bool>.Success(true, "Table deleted successfully."));
        }

        [HttpPost("{id:guid}/activate")]
        [RequirePermission("table.update")]
        public async Task<ActionResult<ApiResponse<TableResponse>>> ActivateTable(Guid id)
        {
            var response = await _tableService.ActivateTableAsync(id);
            return Ok(ApiResponse<TableResponse>.Success(response, "Table activated successfully."));
        }

        [HttpPost("{id:guid}/deactivate")]
        [RequirePermission("table.update")]
        public async Task<ActionResult<ApiResponse<TableResponse>>> DeactivateTable(Guid id)
        {
            var response = await _tableService.DeactivateTableAsync(id);
            return Ok(ApiResponse<TableResponse>.Success(response, "Table deactivated successfully."));
        }

        [HttpPost("{id:guid}/qr/regenerate")]
        [RequirePermission("table.update")]
        public async Task<ActionResult<ApiResponse<TableResponse>>> RegenerateQr(Guid id)
        {
            var response = await _tableService.RegenerateQrTokenAsync(id);
            return Ok(ApiResponse<TableResponse>.Success(response, "Table QR token regenerated successfully."));
        }
    }
}
