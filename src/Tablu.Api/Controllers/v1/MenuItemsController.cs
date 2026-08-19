using System;
using System.Collections.Generic;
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
    [Authorize]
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

        [HttpDelete("{id:guid}")]
        [RequirePermission("menu.delete")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteItem(Guid id)
        {
            await _menuService.DeleteItemAsync(id);
            return Ok(ApiResponse<bool>.Success(true, "Menu item deleted/archived successfully."));
        }
    }
}
