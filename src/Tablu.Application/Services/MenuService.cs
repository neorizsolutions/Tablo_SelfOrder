using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablu.Application.Common.Interfaces;
using Tablu.Application.Menu;
using Tablu.Domain.Entities;
using Tablu.Domain.Exceptions;

namespace Tablu.Application.Services
{
    public class MenuService : IMenuService
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentTenant _currentTenant;

        public MenuService(IApplicationDbContext context, ICurrentTenant currentTenant)
        {
            _context = context;
            _currentTenant = currentTenant;
        }

        private Guid GetRequiredTenantId()
        {
            if (!_currentTenant.Id.HasValue)
            {
                throw new DomainException("Tenant context is required.");
            }
            return _currentTenant.Id.Value;
        }

        #region Category Operations

        public async Task<MenuCategoryResponse> CreateCategoryAsync(CreateMenuCategoryRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();

            var exists = await _context.MenuCategories
                .AnyAsync(c => c.RestaurantId == tenantId && c.Name.ToLower() == request.Name.ToLower(), cancellationToken);

            if (exists)
            {
                throw new DomainException($"A category named '{request.Name}' already exists.");
            }

            var category = new MenuCategory
            {
                Name = request.Name,
                Description = request.Description,
                DisplayOrder = request.DisplayOrder,
                IsActive = request.IsActive,
                RestaurantId = tenantId
            };

            await _context.MenuCategories.AddAsync(category, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return new MenuCategoryResponse(category.Id, category.RestaurantId, category.Name, category.Description, category.DisplayOrder, category.IsActive);
        }

        public async Task<IEnumerable<MenuCategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var categories = await _context.MenuCategories
                .Where(c => c.RestaurantId == tenantId)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToListAsync(cancellationToken);

            return categories.Select(c => new MenuCategoryResponse(c.Id, c.RestaurantId, c.Name, c.Description, c.DisplayOrder, c.IsActive));
        }

        public async Task<MenuCategoryResponse> GetCategoryByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var category = await _context.MenuCategories
                .FirstOrDefaultAsync(c => c.Id == id && c.RestaurantId == tenantId, cancellationToken);

            if (category == null)
            {
                throw new KeyNotFoundException("Menu category not found.");
            }

            return new MenuCategoryResponse(category.Id, category.RestaurantId, category.Name, category.Description, category.DisplayOrder, category.IsActive);
        }

        public async Task<MenuCategoryResponse> UpdateCategoryAsync(Guid id, UpdateMenuCategoryRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var category = await _context.MenuCategories
                .FirstOrDefaultAsync(c => c.Id == id && c.RestaurantId == tenantId, cancellationToken);

            if (category == null)
            {
                throw new KeyNotFoundException("Menu category not found.");
            }

            if (category.Name.ToLower() != request.Name.ToLower())
            {
                var exists = await _context.MenuCategories
                    .AnyAsync(c => c.RestaurantId == tenantId && c.Name.ToLower() == request.Name.ToLower(), cancellationToken);

                if (exists)
                {
                    throw new DomainException($"A category named '{request.Name}' already exists.");
                }
            }

            category.Name = request.Name;
            category.Description = request.Description;
            category.DisplayOrder = request.DisplayOrder;
            category.IsActive = request.IsActive;
            category.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new MenuCategoryResponse(category.Id, category.RestaurantId, category.Name, category.Description, category.DisplayOrder, category.IsActive);
        }

        public async Task<MenuCategoryResponse> ActivateCategoryAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var category = await _context.MenuCategories
                .FirstOrDefaultAsync(c => c.Id == id && c.RestaurantId == tenantId, cancellationToken);

            if (category == null)
            {
                throw new KeyNotFoundException("Menu category not found.");
            }

            category.IsActive = true;
            category.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new MenuCategoryResponse(category.Id, category.RestaurantId, category.Name, category.Description, category.DisplayOrder, category.IsActive);
        }

        public async Task<MenuCategoryResponse> DeactivateCategoryAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var category = await _context.MenuCategories
                .FirstOrDefaultAsync(c => c.Id == id && c.RestaurantId == tenantId, cancellationToken);

            if (category == null)
            {
                throw new KeyNotFoundException("Menu category not found.");
            }

            category.IsActive = false;
            category.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new MenuCategoryResponse(category.Id, category.RestaurantId, category.Name, category.Description, category.DisplayOrder, category.IsActive);
        }

        public async Task DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var category = await _context.MenuCategories
                .FirstOrDefaultAsync(c => c.Id == id && c.RestaurantId == tenantId, cancellationToken);

            if (category == null)
            {
                throw new KeyNotFoundException("Menu category not found.");
            }

            // Historical Data Rule: Do not physically delete category if it contains items
            var hasItems = await _context.MenuItems
                .IgnoreQueryFilters() // check all items globally to avoid deletion if archived items exist
                .AnyAsync(i => i.MenuCategoryId == id, cancellationToken);

            if (hasItems)
            {
                throw new DomainException("Cannot delete category containing menu items. Deactivate or archive it instead.");
            }

            _context.MenuCategories.Remove(category);
            await _context.SaveChangesAsync(cancellationToken);
        }

        #endregion

        #region MenuItem Operations

        private async Task ValidateCategoryOwnershipAsync(Guid categoryId, Guid tenantId, CancellationToken cancellationToken)
        {
            var category = await _context.MenuCategories
                .FirstOrDefaultAsync(c => c.Id == categoryId && c.RestaurantId == tenantId, cancellationToken);

            if (category == null)
            {
                throw new DomainException("Invalid category selection. The category must belong to the same restaurant.");
            }
        }

        public async Task<MenuItemResponse> CreateItemAsync(CreateMenuItemRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();

            // Validate cross-tenant category ownership
            await ValidateCategoryOwnershipAsync(request.MenuCategoryId, tenantId, cancellationToken);

            var exists = await _context.MenuItems
                .AnyAsync(i => i.MenuCategoryId == request.MenuCategoryId && i.Name.ToLower() == request.Name.ToLower(), cancellationToken);

            if (exists)
            {
                throw new DomainException($"A menu item named '{request.Name}' already exists in this category.");
            }

            var item = new MenuItem
            {
                MenuCategoryId = request.MenuCategoryId,
                Name = request.Name,
                Description = request.Description,
                Price = request.Price,
                Image = request.Image,
                IsAvailable = request.IsAvailable,
                IsActive = request.IsActive,
                DisplayOrder = request.DisplayOrder,
                RestaurantId = tenantId
            };

            await _context.MenuItems.AddAsync(item, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return new MenuItemResponse(item.Id, item.RestaurantId, item.MenuCategoryId, item.Name, item.Description, item.Price, item.Image, item.IsAvailable, item.IsActive, item.DisplayOrder);
        }

        public async Task<IEnumerable<MenuItemResponse>> GetItemsAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var items = await _context.MenuItems
                .Where(i => i.RestaurantId == tenantId)
                .OrderBy(i => i.DisplayOrder)
                .ThenBy(i => i.Name)
                .ToListAsync(cancellationToken);

            return items.Select(i => new MenuItemResponse(i.Id, i.RestaurantId, i.MenuCategoryId, i.Name, i.Description, i.Price, i.Image, i.IsAvailable, i.IsActive, i.DisplayOrder));
        }

        public async Task<MenuItemResponse> GetItemByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var item = await _context.MenuItems
                .FirstOrDefaultAsync(i => i.Id == id && i.RestaurantId == tenantId, cancellationToken);

            if (item == null)
            {
                throw new KeyNotFoundException("Menu item not found.");
            }

            return new MenuItemResponse(item.Id, item.RestaurantId, item.MenuCategoryId, item.Name, item.Description, item.Price, item.Image, item.IsAvailable, item.IsActive, item.DisplayOrder);
        }

        public async Task<MenuItemResponse> UpdateItemAsync(Guid id, UpdateMenuItemRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var item = await _context.MenuItems
                .FirstOrDefaultAsync(i => i.Id == id && i.RestaurantId == tenantId, cancellationToken);

            if (item == null)
            {
                throw new KeyNotFoundException("Menu item not found.");
            }

            // Validate category ownership
            await ValidateCategoryOwnershipAsync(request.MenuCategoryId, tenantId, cancellationToken);

            if (item.Name.ToLower() != request.Name.ToLower() || item.MenuCategoryId != request.MenuCategoryId)
            {
                var exists = await _context.MenuItems
                    .AnyAsync(i => i.MenuCategoryId == request.MenuCategoryId && i.Name.ToLower() == request.Name.ToLower(), cancellationToken);

                if (exists)
                {
                    throw new DomainException($"A menu item named '{request.Name}' already exists in this category.");
                }
            }

            item.MenuCategoryId = request.MenuCategoryId;
            item.Name = request.Name;
            item.Description = request.Description;
            item.Price = request.Price;
            item.Image = request.Image;
            item.IsAvailable = request.IsAvailable;
            item.IsActive = request.IsActive;
            item.DisplayOrder = request.DisplayOrder;
            item.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new MenuItemResponse(item.Id, item.RestaurantId, item.MenuCategoryId, item.Name, item.Description, item.Price, item.Image, item.IsAvailable, item.IsActive, item.DisplayOrder);
        }

        public async Task<MenuItemResponse> ActivateItemAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var item = await _context.MenuItems
                .FirstOrDefaultAsync(i => i.Id == id && i.RestaurantId == tenantId, cancellationToken);

            if (item == null)
            {
                throw new KeyNotFoundException("Menu item not found.");
            }

            item.IsActive = true;
            item.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new MenuItemResponse(item.Id, item.RestaurantId, item.MenuCategoryId, item.Name, item.Description, item.Price, item.Image, item.IsAvailable, item.IsActive, item.DisplayOrder);
        }

        public async Task<MenuItemResponse> DeactivateItemAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var item = await _context.MenuItems
                .FirstOrDefaultAsync(i => i.Id == id && i.RestaurantId == tenantId, cancellationToken);

            if (item == null)
            {
                throw new KeyNotFoundException("Menu item not found.");
            }

            item.IsActive = false;
            item.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new MenuItemResponse(item.Id, item.RestaurantId, item.MenuCategoryId, item.Name, item.Description, item.Price, item.Image, item.IsAvailable, item.IsActive, item.DisplayOrder);
        }

        public async Task<MenuItemResponse> SetItemAvailabilityAsync(Guid id, bool isAvailable, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var item = await _context.MenuItems
                .FirstOrDefaultAsync(i => i.Id == id && i.RestaurantId == tenantId, cancellationToken);

            if (item == null)
            {
                throw new KeyNotFoundException("Menu item not found.");
            }

            item.IsAvailable = isAvailable;
            item.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new MenuItemResponse(item.Id, item.RestaurantId, item.MenuCategoryId, item.Name, item.Description, item.Price, item.Image, item.IsAvailable, item.IsActive, item.DisplayOrder);
        }

        public async Task DeleteItemAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var item = await _context.MenuItems
                .FirstOrDefaultAsync(i => i.Id == id && i.RestaurantId == tenantId, cancellationToken);

            if (item == null)
            {
                throw new KeyNotFoundException("Menu item not found.");
            }

            // Historical Data Rule: Do not physically delete menu items to avoid breaking future order records.
            // Soft delete/archiving by deactivating the item.
            item.IsActive = false;
            item.LastModifiedUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<PublicMenuResponse> GetPublicMenuAsync(string qrToken, CancellationToken cancellationToken = default)
        {
            var table = await _context.RestaurantTables
                .Include(t => t.Restaurant)
                .ThenInclude(r => r.Settings)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.QrToken == qrToken, cancellationToken);

            if (table == null)
            {
                throw new KeyNotFoundException("Invalid or expired QR code.");
            }

            if (!table.IsActive)
            {
                throw new DomainException("This table is currently unavailable for ordering.");
            }

            if (table.Restaurant.Settings == null || !table.Restaurant.Settings.OrderingEnabled)
            {
                throw new DomainException("Online ordering is currently unavailable.");
            }

            var restaurantId = table.RestaurantId;

            var categories = await _context.MenuCategories
                .Include(c => c.Items)
                .IgnoreQueryFilters()
                .Where(c => c.RestaurantId == restaurantId && c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToListAsync(cancellationToken);

            var publicCategories = categories.Select(c => new PublicMenuCategoryResponse(
                c.Id,
                c.Name,
                c.Description,
                c.DisplayOrder,
                c.Items
                    .Where(i => i.IsActive && i.IsAvailable)
                    .OrderBy(i => i.DisplayOrder)
                    .ThenBy(i => i.Name)
                    .Select(i => new PublicMenuItemResponse(i.Id, i.Name, i.Description, i.Price, i.Image, i.IsAvailable, i.DisplayOrder))
            )).ToList();

            return new PublicMenuResponse(
                table.Restaurant.Name,
                table.Restaurant.Logo,
                table.TableNumber,
                table.Restaurant.Settings.Currency,
                table.Restaurant.Settings.OrderingEnabled,
                publicCategories
            );
        }

        #endregion
    }
}
