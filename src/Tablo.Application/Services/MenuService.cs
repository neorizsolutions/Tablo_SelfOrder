using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using System.IO;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Menu;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;

namespace Tablo.Application.Services
{
    public class MenuService : IMenuService
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentTenant _currentTenant;
        private readonly IStorageService _storageService;
        private readonly ICurrentUser? _currentUser;
        private readonly IInventoryNotifier? _inventoryNotifier;

        public MenuService(
            IApplicationDbContext context,
            ICurrentTenant currentTenant,
            IStorageService storageService,
            ICurrentUser? currentUser = null,
            IInventoryNotifier? inventoryNotifier = null)
        {
            _context = context;
            _currentTenant = currentTenant;
            _storageService = storageService;
            _currentUser = currentUser;
            _inventoryNotifier = inventoryNotifier;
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

        public static string? NormalizeImageKey(string? image)
        {
            if (string.IsNullOrWhiteSpace(image))
            {
                return null;
            }

            if (Uri.TryCreate(image, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                var path = uri.AbsolutePath.TrimStart('/');
                var restaurantIdx = path.IndexOf("restaurants/", StringComparison.OrdinalIgnoreCase);
                if (restaurantIdx >= 0)
                {
                    return Uri.UnescapeDataString(path.Substring(restaurantIdx));
                }
            }

            return image;
        }

        private async Task<string?> GetImageUrlAsync(string? imageKey)
        {
            if (string.IsNullOrWhiteSpace(imageKey))
            {
                return null;
            }

            if (imageKey.StartsWith("/"))
            {
                return imageKey;
            }

            if (Uri.TryCreate(imageKey, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                var path = uri.AbsolutePath.TrimStart('/');
                var restaurantIdx = path.IndexOf("restaurants/", StringComparison.OrdinalIgnoreCase);
                if (restaurantIdx >= 0)
                {
                    var durableKey = Uri.UnescapeDataString(path.Substring(restaurantIdx));
                    return await _storageService.GetPresignedUrlAsync(durableKey, TimeSpan.FromHours(1));
                }

                return imageKey;
            }

            return await _storageService.GetPresignedUrlAsync(imageKey, TimeSpan.FromHours(1));
        }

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
                Image = NormalizeImageKey(request.Image),
                IsAvailable = request.IsAvailable,
                IsActive = request.IsActive,
                DisplayOrder = request.DisplayOrder,
                StockTrackingEnabled = request.StockTrackingEnabled,
                StockQuantity = request.StockQuantity,
                LowStockThreshold = request.LowStockThreshold,
                RestaurantId = tenantId
            };

            await _context.MenuItems.AddAsync(item, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            var imageUrl = await GetImageUrlAsync(item.Image);
            return new MenuItemResponse(item.Id, item.RestaurantId, item.MenuCategoryId, item.Name, item.Description, item.Price, imageUrl, item.IsAvailable, item.IsActive, item.DisplayOrder, item.StockTrackingEnabled, item.StockQuantity, item.LowStockThreshold, Enumerable.Empty<MenuModifierResponse>());
        }

        public async Task<IEnumerable<MenuItemResponse>> GetItemsAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var items = await _context.MenuItems
                .Include(i => i.Modifiers)
                .Where(i => i.RestaurantId == tenantId && i.IsActive)
                .OrderBy(i => i.DisplayOrder)
                .ThenBy(i => i.Name)
                .ToListAsync(cancellationToken);

            var itemIds = items.Select(i => i.Id).ToList();
            var activeReservationsByItem = await _context.StockReservations
                .AsNoTracking()
                .Where(r => itemIds.Contains(r.MenuItemId) && r.ExpiresAtUtc > DateTime.UtcNow)
                .GroupBy(r => r.MenuItemId)
                .Select(g => new { MenuItemId = g.Key, TotalReserved = g.Sum(r => r.Quantity) })
                .ToDictionaryAsync(x => x.MenuItemId, x => x.TotalReserved, cancellationToken);

            var responses = new List<MenuItemResponse>();
            foreach (var i in items)
            {
                var imageUrl = await GetImageUrlAsync(i.Image);
                int reserved = activeReservationsByItem.TryGetValue(i.Id, out var rQty) ? rQty : 0;
                int? available = i.StockTrackingEnabled && i.StockQuantity.HasValue
                    ? Math.Max(0, i.StockQuantity.Value - reserved)
                    : i.StockQuantity;

                responses.Add(new MenuItemResponse(
                    i.Id,
                    i.RestaurantId,
                    i.MenuCategoryId,
                    i.Name,
                    i.Description,
                    i.Price,
                    imageUrl,
                    i.IsAvailable,
                    i.IsActive,
                    i.DisplayOrder,
                    i.StockTrackingEnabled,
                    i.StockQuantity,
                    i.LowStockThreshold,
                    i.Modifiers?.Select(m => new MenuModifierResponse(m.Id, m.MenuItemId, m.Name, m.Price, m.IsActive)) ?? Enumerable.Empty<MenuModifierResponse>(),
                    ReservedQuantity: reserved,
                    AvailableQuantity: available
                ));
            }

            return responses;
        }

        public async Task<MenuItemResponse> GetItemByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var item = await _context.MenuItems
                .Include(i => i.Modifiers)
                .FirstOrDefaultAsync(i => i.Id == id && i.RestaurantId == tenantId, cancellationToken);

            if (item == null)
            {
                throw new KeyNotFoundException("Menu item not found.");
            }

            int reserved = await _context.StockReservations
                .AsNoTracking()
                .Where(r => r.MenuItemId == item.Id && r.ExpiresAtUtc > DateTime.UtcNow)
                .SumAsync(r => r.Quantity, cancellationToken);

            int? available = item.StockTrackingEnabled && item.StockQuantity.HasValue
                ? Math.Max(0, item.StockQuantity.Value - reserved)
                : item.StockQuantity;

            var imageUrl = await GetImageUrlAsync(item.Image);
            return new MenuItemResponse(
                item.Id,
                item.RestaurantId,
                item.MenuCategoryId,
                item.Name,
                item.Description,
                item.Price,
                imageUrl,
                item.IsAvailable,
                item.IsActive,
                item.DisplayOrder,
                item.StockTrackingEnabled,
                item.StockQuantity,
                item.LowStockThreshold,
                item.Modifiers?.Select(m => new MenuModifierResponse(m.Id, m.MenuItemId, m.Name, m.Price, m.IsActive)) ?? Enumerable.Empty<MenuModifierResponse>(),
                ReservedQuantity: reserved,
                AvailableQuantity: available
            );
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
            if (request.Image != null)
            {
                item.Image = NormalizeImageKey(request.Image);
            }
            item.IsAvailable = request.IsAvailable;
            item.IsActive = request.IsActive;
            item.DisplayOrder = request.DisplayOrder;
            item.StockTrackingEnabled = request.StockTrackingEnabled;
            item.StockQuantity = request.StockQuantity;
            item.LowStockThreshold = request.LowStockThreshold;
            item.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            var modifiers = await _context.MenuItemModifiers.Where(m => m.MenuItemId == item.Id).ToListAsync(cancellationToken);

            int reserved = await _context.StockReservations
                .AsNoTracking()
                .Where(r => r.MenuItemId == item.Id && r.ExpiresAtUtc > DateTime.UtcNow)
                .SumAsync(r => r.Quantity, cancellationToken);

            int? available = item.StockTrackingEnabled && item.StockQuantity.HasValue
                ? Math.Max(0, item.StockQuantity.Value - reserved)
                : item.StockQuantity;

            var imageUrl = await GetImageUrlAsync(item.Image);
            return new MenuItemResponse(
                item.Id,
                item.RestaurantId,
                item.MenuCategoryId,
                item.Name,
                item.Description,
                item.Price,
                imageUrl,
                item.IsAvailable,
                item.IsActive,
                item.DisplayOrder,
                item.StockTrackingEnabled,
                item.StockQuantity,
                item.LowStockThreshold,
                modifiers.Select(m => new MenuModifierResponse(m.Id, m.MenuItemId, m.Name, m.Price, m.IsActive)),
                ReservedQuantity: reserved,
                AvailableQuantity: available
            );
        }

        public async Task<MenuItemResponse> AdjustStockAsync(Guid id, AdjustStockRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var item = await _context.MenuItems
                .Include(i => i.Modifiers)
                .FirstOrDefaultAsync(i => i.Id == id && i.RestaurantId == tenantId, cancellationToken);

            if (item == null)
            {
                throw new KeyNotFoundException("Menu item not found.");
            }

            int previousQuantity = item.StockQuantity ?? 0;
            int newQuantity;

            if (request.NewQuantity.HasValue)
            {
                if (request.NewQuantity.Value < 0)
                {
                    throw new DomainException("Stock quantity cannot be negative.");
                }
                newQuantity = request.NewQuantity.Value;
            }
            else if (request.Delta.HasValue)
            {
                newQuantity = previousQuantity + request.Delta.Value;
                if (newQuantity < 0)
                {
                    throw new DomainException($"Cannot reduce stock below 0. Current on-hand is {previousQuantity}, requested delta is {request.Delta.Value}.");
                }
            }
            else
            {
                throw new DomainException("Either NewQuantity or Delta must be specified.");
            }

            int delta = newQuantity - previousQuantity;
            item.StockQuantity = newQuantity;
            item.StockTrackingEnabled = true;
            item.LastModifiedUtc = DateTime.UtcNow;

            // Record adjustment event to AuditLogs
            var actorUserId = _currentUser?.Id ?? Guid.Empty;
            var actorRole = _currentUser?.Role ?? "Staff";
            var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Restock / Manual Adjustment" : request.Reason.Trim();

            var auditLog = new AuditLog
            {
                Id = Guid.NewGuid(),
                ActorUserId = actorUserId,
                ActorRole = actorRole,
                Action = AuditAction.InventoryAdjusted,
                RestaurantId = tenantId,
                TimestampUtc = DateTime.UtcNow,
                Reason = reason,
                Details = $"Item '{item.Name}': [On-Hand: {previousQuantity} -> {newQuantity} (Delta: {(delta >= 0 ? "+" : "")}{delta})]{(string.IsNullOrWhiteSpace(request.Notes) ? "" : $" Notes: {request.Notes.Trim()}")}"
            };

            await _context.AuditLogs.AddAsync(auditLog, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            // Calculate active reservations
            int reserved = await _context.StockReservations
                .AsNoTracking()
                .Where(r => r.MenuItemId == item.Id && r.ExpiresAtUtc > DateTime.UtcNow)
                .SumAsync(r => r.Quantity, cancellationToken);

            int available = Math.Max(0, newQuantity - reserved);

            // Broadcast real-time availability via SignalR
            if (_inventoryNotifier != null)
            {
                var activeResQuery = await _context.StockReservations
                    .Where(r => r.MenuItemId == item.Id && r.ExpiresAtUtc > DateTime.UtcNow)
                    .Select(r => new Tablo.Application.Common.Models.PendingReservation(r.Quantity, r.ExpiresAtUtc))
                    .ToListAsync(cancellationToken);

                await _inventoryNotifier.NotifyAvailabilityChangedAsync(tenantId, item.Id, available, activeResQuery);
            }

            var imageUrl = await GetImageUrlAsync(item.Image);
            return new MenuItemResponse(
                item.Id,
                item.RestaurantId,
                item.MenuCategoryId,
                item.Name,
                item.Description,
                item.Price,
                imageUrl,
                item.IsAvailable,
                item.IsActive,
                item.DisplayOrder,
                item.StockTrackingEnabled,
                item.StockQuantity,
                item.LowStockThreshold,
                item.Modifiers?.Select(m => new MenuModifierResponse(m.Id, m.MenuItemId, m.Name, m.Price, m.IsActive)) ?? Enumerable.Empty<MenuModifierResponse>(),
                ReservedQuantity: reserved,
                AvailableQuantity: available
            );
        }

        public async Task<IEnumerable<StockAdjustmentLogResponse>> GetStockAdjustmentsAsync(Guid? menuItemId = null, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var query = _context.AuditLogs
                .AsNoTracking()
                .Where(l => l.RestaurantId == tenantId && l.Action == AuditAction.InventoryAdjusted);

            var logs = await query
                .OrderByDescending(l => l.TimestampUtc)
                .Take(100)
                .ToListAsync(cancellationToken);

            var result = new List<StockAdjustmentLogResponse>();
            foreach (var log in logs)
            {
                string itemName = "Menu Item";
                int prev = 0;
                int next = 0;
                int delta = 0;
                string? notes = null;

                if (!string.IsNullOrWhiteSpace(log.Details))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(log.Details, @"Item '([^']+)': \[On-Hand: (\d+) -> (\d+) \(Delta: ([+-]?\d+)\)\](?: Notes: (.*))?");
                    if (match.Success)
                    {
                        itemName = match.Groups[1].Value;
                        int.TryParse(match.Groups[2].Value, out prev);
                        int.TryParse(match.Groups[3].Value, out next);
                        int.TryParse(match.Groups[4].Value, out delta);
                        if (match.Groups.Count > 5 && !string.IsNullOrWhiteSpace(match.Groups[5].Value))
                        {
                            notes = match.Groups[5].Value.Trim();
                        }
                    }
                }

                result.Add(new StockAdjustmentLogResponse(
                    log.Id,
                    menuItemId ?? Guid.Empty,
                    itemName,
                    prev,
                    next,
                    delta,
                    log.Reason ?? "Manual Adjustment",
                    notes,
                    log.ActorRole,
                    log.TimestampUtc
                ));
            }

            return result;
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

            var modifiers = await _context.MenuItemModifiers.Where(m => m.MenuItemId == item.Id).ToListAsync(cancellationToken);

            var imageUrl = await GetImageUrlAsync(item.Image);
            return new MenuItemResponse(item.Id, item.RestaurantId, item.MenuCategoryId, item.Name, item.Description, item.Price, imageUrl, item.IsAvailable, item.IsActive, item.DisplayOrder, item.StockTrackingEnabled, item.StockQuantity, item.LowStockThreshold, modifiers.Select(m => new MenuModifierResponse(m.Id, m.MenuItemId, m.Name, m.Price, m.IsActive)));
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

            var modifiers = await _context.MenuItemModifiers.Where(m => m.MenuItemId == item.Id).ToListAsync(cancellationToken);

            var imageUrl = await GetImageUrlAsync(item.Image);
            return new MenuItemResponse(item.Id, item.RestaurantId, item.MenuCategoryId, item.Name, item.Description, item.Price, imageUrl, item.IsAvailable, item.IsActive, item.DisplayOrder, item.StockTrackingEnabled, item.StockQuantity, item.LowStockThreshold, modifiers.Select(m => new MenuModifierResponse(m.Id, m.MenuItemId, m.Name, m.Price, m.IsActive)));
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

            var modifiers = await _context.MenuItemModifiers.Where(m => m.MenuItemId == item.Id).ToListAsync(cancellationToken);

            var imageUrl = await GetImageUrlAsync(item.Image);
            return new MenuItemResponse(item.Id, item.RestaurantId, item.MenuCategoryId, item.Name, item.Description, item.Price, imageUrl, item.IsAvailable, item.IsActive, item.DisplayOrder, item.StockTrackingEnabled, item.StockQuantity, item.LowStockThreshold, modifiers.Select(m => new MenuModifierResponse(m.Id, m.MenuItemId, m.Name, m.Price, m.IsActive)));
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

            var hasOrders = await _context.OrderItems.AnyAsync(oi => oi.MenuItemId == id, cancellationToken);

            if (!hasOrders)
            {
                if (!string.IsNullOrEmpty(item.Image))
                {
                    try
                    {
                        await _storageService.DeleteFileAsync(item.Image, cancellationToken);
                    }
                    catch (Exception)
                    {
                        // Swallow exception to ensure item is deleted even if image missing
                    }
                }
                _context.MenuItems.Remove(item);
            }
            else
            {
                // Soft delete/archiving by deactivating the item.
                item.IsActive = false;
                item.LastModifiedUtc = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<MenuItemResponse> UploadItemImageAsync(Guid id, Stream fileStream, string fileName, string contentType, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var item = await _context.MenuItems
                .FirstOrDefaultAsync(i => i.Id == id && i.RestaurantId == tenantId, cancellationToken);

            if (item == null)
            {
                throw new KeyNotFoundException("Menu item not found.");
            }

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                throw new DomainException("Unsupported image format. Allowed formats are JPEG, PNG, WebP.");
            }

            if (fileStream.Length > 5 * 1024 * 1024)
            {
                throw new DomainException("Image size exceeds the 5MB limit.");
            }

            var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
            var prefix = $"restaurants/{tenantId}/menu/{item.Id}";

            var newImageUrl = await _storageService.UploadFileAsync(fileStream, uniqueFileName, contentType, prefix, cancellationToken);

            var oldImageUrl = item.Image;
            item.Image = newImageUrl;
            item.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            if (!string.IsNullOrEmpty(oldImageUrl))
            {
                try
                {
                    await _storageService.DeleteFileAsync(oldImageUrl, cancellationToken);
                }
                catch (Exception)
                {
                    // Swallow exception so upload doesn't fail
                }
            }

            var modifiers = await _context.MenuItemModifiers.Where(m => m.MenuItemId == item.Id).ToListAsync(cancellationToken);

            var imageUrl = await GetImageUrlAsync(item.Image);
            return new MenuItemResponse(item.Id, item.RestaurantId, item.MenuCategoryId, item.Name, item.Description, item.Price, imageUrl, item.IsAvailable, item.IsActive, item.DisplayOrder, item.StockTrackingEnabled, item.StockQuantity, item.LowStockThreshold, modifiers.Select(m => new MenuModifierResponse(m.Id, m.MenuItemId, m.Name, m.Price, m.IsActive)));
        }

        public async Task<MenuItemResponse> RemoveItemImageAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var item = await _context.MenuItems
                .FirstOrDefaultAsync(i => i.Id == id && i.RestaurantId == tenantId, cancellationToken);

            if (item == null)
            {
                throw new KeyNotFoundException("Menu item not found.");
            }

            if (!string.IsNullOrEmpty(item.Image))
            {
                await _storageService.DeleteFileAsync(item.Image, cancellationToken);
                item.Image = null;
                item.LastModifiedUtc = DateTime.UtcNow;
                await _context.SaveChangesAsync(cancellationToken);
            }

            var modifiers = await _context.MenuItemModifiers.Where(m => m.MenuItemId == item.Id).ToListAsync(cancellationToken);

            var imageUrl = await GetImageUrlAsync(item.Image);
            return new MenuItemResponse(item.Id, item.RestaurantId, item.MenuCategoryId, item.Name, item.Description, item.Price, imageUrl, item.IsAvailable, item.IsActive, item.DisplayOrder, item.StockTrackingEnabled, item.StockQuantity, item.LowStockThreshold, modifiers.Select(m => new MenuModifierResponse(m.Id, m.MenuItemId, m.Name, m.Price, m.IsActive)));
        }

        #endregion

        #region Modifier Operations

        public async Task<MenuModifierResponse> CreateModifierAsync(Guid menuItemId, CreateMenuModifierRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();

            var item = await _context.MenuItems
                .FirstOrDefaultAsync(i => i.Id == menuItemId && i.RestaurantId == tenantId, cancellationToken);

            if (item == null)
            {
                throw new KeyNotFoundException("Menu item not found.");
            }

            var modifier = new MenuItemModifier
            {
                MenuItemId = menuItemId,
                RestaurantId = tenantId,
                Name = request.Name,
                Price = request.Price,
                IsActive = request.IsActive
            };

            await _context.MenuItemModifiers.AddAsync(modifier, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return new MenuModifierResponse(modifier.Id, modifier.MenuItemId, modifier.Name, modifier.Price, modifier.IsActive);
        }

        public async Task<MenuModifierResponse> UpdateModifierAsync(Guid menuItemId, Guid modifierId, UpdateMenuModifierRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();

            var modifier = await _context.MenuItemModifiers
                .FirstOrDefaultAsync(m => m.Id == modifierId && m.MenuItemId == menuItemId && m.RestaurantId == tenantId, cancellationToken);

            if (modifier == null)
            {
                throw new KeyNotFoundException("Modifier not found.");
            }

            modifier.Name = request.Name;
            modifier.Price = request.Price;
            modifier.IsActive = request.IsActive;
            modifier.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new MenuModifierResponse(modifier.Id, modifier.MenuItemId, modifier.Name, modifier.Price, modifier.IsActive);
        }

        public async Task DeleteModifierAsync(Guid menuItemId, Guid modifierId, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();

            var modifier = await _context.MenuItemModifiers
                .FirstOrDefaultAsync(m => m.Id == modifierId && m.MenuItemId == menuItemId && m.RestaurantId == tenantId, cancellationToken);

            if (modifier == null)
            {
                throw new KeyNotFoundException("Modifier not found.");
            }

            // Soft delete
            modifier.IsActive = false;
            modifier.LastModifiedUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }

        #endregion

        public async Task<PublicMenuResponse> GetPublicMenuAsync(string qrToken, CancellationToken cancellationToken = default)
        {
            // 1. Try to resolve as a Restaurant Common QR
            var restaurant = await _context.Restaurants
                .AsNoTracking()
                .Include(r => r.Settings)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.QrToken == qrToken, cancellationToken);

            Guid restaurantId;
            string restaurantName;
            string? restaurantLogo;
            string? tableNumber = null;
            bool orderingEnabled = false;
            string currency = "INR";

            if (restaurant != null)
            {
                if (!restaurant.IsActive)
                {
                    throw new DomainException("This restaurant is currently not accepting online orders.");
                }

                if (restaurant.AccessStatus != Tablo.Domain.Enums.AccessStatus.Active)
                {
                    throw new DomainException("Ordering Currently Unavailable");
                }

                restaurantId = restaurant.Id;
                restaurantName = restaurant.Name;
                restaurantLogo = await GetImageUrlAsync(restaurant.Logo);
                orderingEnabled = restaurant.Settings?.OrderingEnabled == true;
                currency = restaurant.Settings?.Currency ?? "INR";
            }
            else
            {
                // 2. Try to resolve as a Table QR
                var table = await _context.RestaurantTables
                    .AsNoTracking()
                    .Include(t => t.Restaurant)
                    .ThenInclude(r => r.Settings)
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(t => t.QrToken == qrToken, cancellationToken);

                if (table == null)
                {
                    throw new KeyNotFoundException("Invalid or expired QR code.");
                }

                if (!table.Restaurant.IsActive)
                {
                    throw new DomainException("This restaurant is currently not accepting online orders.");
                }

                if (table.Restaurant.AccessStatus != Tablo.Domain.Enums.AccessStatus.Active)
                {
                    throw new DomainException("Ordering Currently Unavailable");
                }

                if (!table.IsActive)
                {
                    throw new DomainException("This table is currently unavailable for ordering.");
                }

                restaurantId = table.RestaurantId;
                restaurantName = table.Restaurant.Name;
                restaurantLogo = await GetImageUrlAsync(table.Restaurant.Logo);
                tableNumber = table.TableNumber;
                orderingEnabled = table.Restaurant.Settings?.OrderingEnabled == true;
                currency = table.Restaurant.Settings?.Currency ?? "INR";
            }

            if (!orderingEnabled)
            {
                throw new DomainException("Online ordering is currently unavailable.");
            }

            var categories = await _context.MenuCategories
                .AsNoTracking()
                .Include(c => c.Items)
                    .ThenInclude(i => i.Modifiers)
                .IgnoreQueryFilters()
                .Where(c => c.RestaurantId == restaurantId && c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToListAsync(cancellationToken);

            var activeItemsIds = categories.SelectMany(c => c.Items)
                .Where(i => i.IsActive && i.IsAvailable && i.StockTrackingEnabled)
                .Select(i => i.Id)
                .ToList();

            var activeReservationsByItem = await _context.StockReservations
                .AsNoTracking()
                .Where(r => activeItemsIds.Contains(r.MenuItemId) && r.ExpiresAtUtc > DateTime.UtcNow)
                .GroupBy(r => r.MenuItemId)
                .Select(g => new { MenuItemId = g.Key, TotalReserved = g.Sum(r => r.Quantity) })
                .ToDictionaryAsync(x => x.MenuItemId, x => x.TotalReserved, cancellationToken);

            var publicCategories = new List<PublicMenuCategoryResponse>();
            foreach (var c in categories)
            {
                var activeItems = c.Items
                    .Where(i => i.IsActive && i.IsAvailable)
                    .OrderBy(i => i.DisplayOrder)
                    .ThenBy(i => i.Name)
                    .ToList();

                if (!activeItems.Any())
                {
                    continue;
                }

                var publicItems = new List<PublicMenuItemResponse>();
                foreach (var i in activeItems)
                {
                    var imageUrl = await GetImageUrlAsync(i.Image);
                    var publicModifiers = i.Modifiers
                        .Where(m => m.IsActive)
                        .Select(m => new PublicMenuModifierResponse(m.Id, m.Name, m.Price))
                        .ToList();

                    int? availableStock = i.StockQuantity;
                    if (i.StockTrackingEnabled && availableStock.HasValue)
                    {
                        var reserved = activeReservationsByItem.TryGetValue(i.Id, out var qty) ? qty : 0;
                        availableStock = Math.Max(0, availableStock.Value - reserved);
                    }

                    publicItems.Add(new PublicMenuItemResponse(
                        i.Id,
                        i.Name,
                        i.Description,
                        i.Price,
                        imageUrl,
                        i.IsAvailable,
                        i.DisplayOrder,
                        i.StockTrackingEnabled,
                        availableStock,
                        i.LowStockThreshold,
                        publicModifiers
                    ));
                }

                publicCategories.Add(new PublicMenuCategoryResponse(
                    c.Id,
                    c.Name,
                    c.Description,
                    c.DisplayOrder,
                    publicItems
                ));
            }

            return new PublicMenuResponse(
                restaurantName,
                restaurantLogo,
                tableNumber,
                currency,
                orderingEnabled,
                publicCategories,
                Tablo.Application.Menu.MenuThemeResponse.FromRestaurant(await _context.Restaurants.IgnoreQueryFilters()
                    .AsNoTracking().SingleAsync(r => r.Id == restaurantId, cancellationToken))
            );
        }
    }
}
