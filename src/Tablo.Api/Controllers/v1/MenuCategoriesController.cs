using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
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
    [Route("api/v{version:apiVersion}/menu/categories")]
    public class MenuCategoriesController : ApiControllerBase
    {
        private readonly IMenuService _menuService;

        public MenuCategoriesController(IMenuService menuService)
        {
            _menuService = menuService;
        }

        [HttpGet]
        [RequirePermission("menu.view")]
        public async Task<ActionResult<ApiResponse<IEnumerable<MenuCategoryResponse>>>> GetCategories()
        {
            var response = await _menuService.GetCategoriesAsync();
            return Ok(ApiResponse<IEnumerable<MenuCategoryResponse>>.Success(response, "Menu categories retrieved successfully."));
        }

        [HttpGet("{id:guid}")]
        [RequirePermission("menu.view")]
        public async Task<ActionResult<ApiResponse<MenuCategoryResponse>>> GetCategory(Guid id)
        {
            var response = await _menuService.GetCategoryByIdAsync(id);
            return Ok(ApiResponse<MenuCategoryResponse>.Success(response, "Menu category retrieved successfully."));
        }

        [HttpPost]
        [RequirePermission("menu.create")]
        public async Task<ActionResult<ApiResponse<MenuCategoryResponse>>> CreateCategory([FromBody] CreateMenuCategoryRequest request)
        {
            var response = await _menuService.CreateCategoryAsync(request);
            return Ok(ApiResponse<MenuCategoryResponse>.Success(response, "Menu category created successfully."));
        }

        [HttpPut("{id:guid}")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<MenuCategoryResponse>>> UpdateCategory(Guid id, [FromBody] UpdateMenuCategoryRequest request)
        {
            var response = await _menuService.UpdateCategoryAsync(id, request);
            return Ok(ApiResponse<MenuCategoryResponse>.Success(response, "Menu category updated successfully."));
        }

        [HttpPost("{id:guid}/activate")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<MenuCategoryResponse>>> ActivateCategory(Guid id)
        {
            var response = await _menuService.ActivateCategoryAsync(id);
            return Ok(ApiResponse<MenuCategoryResponse>.Success(response, "Menu category activated successfully."));
        }

        [HttpPost("{id:guid}/deactivate")]
        [RequirePermission("menu.update")]
        public async Task<ActionResult<ApiResponse<MenuCategoryResponse>>> DeactivateCategory(Guid id)
        {
            var response = await _menuService.DeactivateCategoryAsync(id);
            return Ok(ApiResponse<MenuCategoryResponse>.Success(response, "Menu category deactivated successfully."));
        }

        [HttpDelete("{id:guid}")]
        [RequirePermission("menu.delete")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteCategory(Guid id)
        {
            await _menuService.DeleteCategoryAsync(id);
            return Ok(ApiResponse<bool>.Success(true, "Menu category deleted successfully."));
        }
    }
}
