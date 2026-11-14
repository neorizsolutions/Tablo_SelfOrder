using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Tablo.Application.Menu;
using System.IO;

namespace Tablo.Application.Common.Interfaces
{
    public interface IMenuService
    {
        // Category Operations
        Task<MenuCategoryResponse> CreateCategoryAsync(CreateMenuCategoryRequest request, CancellationToken cancellationToken = default);
        Task<IEnumerable<MenuCategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken = default);
        Task<MenuCategoryResponse> GetCategoryByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<MenuCategoryResponse> UpdateCategoryAsync(Guid id, UpdateMenuCategoryRequest request, CancellationToken cancellationToken = default);
        Task<MenuCategoryResponse> ActivateCategoryAsync(Guid id, CancellationToken cancellationToken = default);
        Task<MenuCategoryResponse> DeactivateCategoryAsync(Guid id, CancellationToken cancellationToken = default);
        Task DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default);

        // MenuItem Operations
        Task<MenuItemResponse> CreateItemAsync(CreateMenuItemRequest request, CancellationToken cancellationToken = default);
        Task<IEnumerable<MenuItemResponse>> GetItemsAsync(CancellationToken cancellationToken = default);
        Task<MenuItemResponse> GetItemByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<MenuItemResponse> UpdateItemAsync(Guid id, UpdateMenuItemRequest request, CancellationToken cancellationToken = default);
        Task<MenuItemResponse> ActivateItemAsync(Guid id, CancellationToken cancellationToken = default);
        Task<MenuItemResponse> DeactivateItemAsync(Guid id, CancellationToken cancellationToken = default);
        Task<MenuItemResponse> SetItemAvailabilityAsync(Guid id, bool isAvailable, CancellationToken cancellationToken = default);
        Task<MenuItemResponse> AdjustStockAsync(Guid id, AdjustStockRequest request, CancellationToken cancellationToken = default);
        Task<IEnumerable<StockAdjustmentLogResponse>> GetStockAdjustmentsAsync(Guid? menuItemId = null, CancellationToken cancellationToken = default);
        Task<MenuItemResponse> UploadItemImageAsync(Guid id, Stream fileStream, string fileName, string contentType, CancellationToken cancellationToken = default);
        Task<MenuItemResponse> RemoveItemImageAsync(Guid id, CancellationToken cancellationToken = default);
        Task DeleteItemAsync(Guid id, CancellationToken cancellationToken = default);

        // Modifier Operations
        Task<MenuModifierResponse> CreateModifierAsync(Guid menuItemId, CreateMenuModifierRequest request, CancellationToken cancellationToken = default);
        Task<MenuModifierResponse> UpdateModifierAsync(Guid menuItemId, Guid modifierId, UpdateMenuModifierRequest request, CancellationToken cancellationToken = default);
        Task DeleteModifierAsync(Guid menuItemId, Guid modifierId, CancellationToken cancellationToken = default);

        // Public Operations
        Task<PublicMenuResponse> GetPublicMenuAsync(string qrToken, CancellationToken cancellationToken = default);
    }
}
