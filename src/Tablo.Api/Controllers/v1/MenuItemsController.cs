using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Tablo.Api.Common;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Menu;

using Tablo.Api.Filters;

namespace Tablo.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [Authorize]
    [RequireActiveRestaurant]
    [Route("api/v{version:apiVersion}/menu/items")]
    public class MenuItemsController : ApiControllerBase
    {
        private readonly IMenuService _menuService;

        public MenuItemsController(IMenuService menuService)
        {
            _menuService = menuService;
        }

        [HttpGet]
        [RequirePermission("menu.view")]
        public async Task<ActionResult<ApiResponse<IEnumerable<MenuItemResponse>>>> GetItems()
        {
            var response = await _menuService.GetItemsAsync();
            return Ok(ApiResponse<IEnumerable<MenuItemResponse>>.Success(response, "Menu items retrieved successfully."));
        }

        [HttpGet("{id:guid}")]
        [RequirePermission("menu.view")]
        public async Task<ActionResult<ApiResponse<MenuItemResponse>>> GetItem(Guid id)
        {
            var response = await _menuService.GetItemByIdAsync(id);
            return Ok(ApiResponse<MenuItemResponse>.Success(response, "Menu item retrieved successfully."));
        }

        [HttpPost]
        [RequirePermission("menu.create")]
        public async Task<ActionResult<ApiResponse<MenuItemResponse>>> CreateItem([FromBody] CreateMenuItemRequest request)
        {
            var response = await _menuService.CreateItemAsync(request);
            return Ok(ApiResponse<MenuItemResponse>.Success(response, "Menu item created successfully."));
        }

        [HttpPut("{id:guid}")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<MenuItemResponse>>> UpdateItem(Guid id, [FromBody] UpdateMenuItemRequest request)
        {
            var response = await _menuService.UpdateItemAsync(id, request);
            return Ok(ApiResponse<MenuItemResponse>.Success(response, "Menu item updated successfully."));
        }

        [HttpPost("{id:guid}/activate")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<MenuItemResponse>>> ActivateItem(Guid id)
        {
            var response = await _menuService.ActivateItemAsync(id);
            return Ok(ApiResponse<MenuItemResponse>.Success(response, "Menu item activated successfully."));
        }

        [HttpPost("{id:guid}/deactivate")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<MenuItemResponse>>> DeactivateItem(Guid id)
        {
            var response = await _menuService.DeactivateItemAsync(id);
            return Ok(ApiResponse<MenuItemResponse>.Success(response, "Menu item deactivated successfully."));
        }

        [HttpPost("{id:guid}/availability")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<MenuItemResponse>>> SetAvailability(Guid id, [FromBody] UpdateAvailabilityRequest request)
        {
            var response = await _menuService.SetItemAvailabilityAsync(id, request.IsAvailable);
            return Ok(ApiResponse<MenuItemResponse>.Success(response, "Menu item availability updated successfully."));
        }

        [HttpPost("{id:guid}/adjust-stock")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<MenuItemResponse>>> AdjustStock(Guid id, [FromBody] AdjustStockRequest request)
        {
            var response = await _menuService.AdjustStockAsync(id, request);
            return Ok(ApiResponse<MenuItemResponse>.Success(response, "Stock adjusted successfully."));
        }

        [HttpGet("stock-adjustments")]
        [RequirePermission("menu.view")]
        public async Task<ActionResult<ApiResponse<IEnumerable<StockAdjustmentLogResponse>>>> GetStockAdjustments([FromQuery] Guid? menuItemId = null)
        {
            var response = await _menuService.GetStockAdjustmentsAsync(menuItemId);
            return Ok(ApiResponse<IEnumerable<StockAdjustmentLogResponse>>.Success(response, "Stock adjustment history retrieved successfully."));
        }

        [HttpDelete("{id:guid}")]
        [RequirePermission("menu.delete")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteItem(Guid id)
        {
            await _menuService.DeleteItemAsync(id);
            return Ok(ApiResponse<bool>.Success(true, "Menu item deleted/archived successfully."));
        }

        [HttpPost("{id:guid}/image")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<MenuItemResponse>>> UploadImage(Guid id, IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(ApiResponse<MenuItemResponse>.Failure("No file was uploaded."));
            }

            using var stream = file.OpenReadStream();
            var response = await _menuService.UploadItemImageAsync(id, stream, file.FileName, file.ContentType);
            return Ok(ApiResponse<MenuItemResponse>.Success(response, "Menu item image uploaded successfully."));
        }

        [HttpDelete("{id:guid}/image")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<MenuItemResponse>>> DeleteImage(Guid id)
        {
            var response = await _menuService.RemoveItemImageAsync(id);
            return Ok(ApiResponse<MenuItemResponse>.Success(response, "Menu item image removed successfully."));
        }

        [HttpPost("{id:guid}/modifiers")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<MenuModifierResponse>>> AddModifier(Guid id, [FromBody] CreateMenuModifierRequest request)
        {
            var response = await _menuService.CreateModifierAsync(id, request);
            return Ok(ApiResponse<MenuModifierResponse>.Success(response, "Modifier added successfully."));
        }

        [HttpPut("{id:guid}/modifiers/{modifierId:guid}")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<MenuModifierResponse>>> UpdateModifier(Guid id, Guid modifierId, [FromBody] UpdateMenuModifierRequest request)
        {
            var response = await _menuService.UpdateModifierAsync(id, modifierId, request);
            return Ok(ApiResponse<MenuModifierResponse>.Success(response, "Modifier updated successfully."));
        }

        [HttpDelete("{id:guid}/modifiers/{modifierId:guid}")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteModifier(Guid id, Guid modifierId)
        {
            await _menuService.DeleteModifierAsync(id, modifierId);
            return Ok(ApiResponse<bool>.Success(true, "Modifier deleted successfully."));
        }
    }
}
