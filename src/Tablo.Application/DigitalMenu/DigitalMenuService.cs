using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Domain.Common;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;

namespace Tablo.Application.DigitalMenu
{
    public class DigitalMenuService : IDigitalMenuService
    {
        private readonly IApplicationDbContext _context;
        private readonly IRestaurantEntitlementService _entitlementService;
        private readonly IStorageService _storageService;

        public DigitalMenuService(
            IApplicationDbContext context,
            IRestaurantEntitlementService entitlementService,
            IStorageService storageService)
        {
            _context = context;
            _entitlementService = entitlementService;
            _storageService = storageService;
        }

        public async Task<PublicDigitalMenuResponse> GetPublicDigitalMenuAsync(string qrToken, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(qrToken))
            {
                throw new DomainException("QR token cannot be empty.");
            }

            // 1. Try to resolve as a Restaurant Common QR
            var restaurant = await _context.Restaurants
                .AsNoTracking()
                .Include(r => r.Settings)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.QrToken == qrToken, cancellationToken);

            Guid restaurantId;
            string restaurantName;
            string? restaurantAddress;
            string? restaurantPhone;
            string? restaurantLogo;
            string currency = "INR";

            if (restaurant != null)
            {
                if (!restaurant.IsActive)
                {
                    throw new DomainException("This restaurant is currently closed.");
                }

                if (restaurant.AccessStatus != AccessStatus.Active)
                {
                    throw new DomainException("Menu Currently Unavailable");
                }

                restaurantId = restaurant.Id;
                restaurantName = restaurant.Name;
                restaurantAddress = restaurant.Address;
                restaurantPhone = restaurant.Phone;
                restaurantLogo = await ResolveImageUrlAsync(restaurant.Logo);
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
                    throw new DomainException("This restaurant is currently closed.");
                }

                if (table.Restaurant.AccessStatus != AccessStatus.Active)
                {
                    throw new DomainException("Menu Currently Unavailable");
                }

                restaurantId = table.RestaurantId;
                restaurantName = table.Restaurant.Name;
                restaurantAddress = table.Restaurant.Address;
                restaurantPhone = table.Restaurant.Phone;
                restaurantLogo = await ResolveImageUrlAsync(table.Restaurant.Logo);
                currency = table.Restaurant.Settings?.Currency ?? "INR";
            }

            // 3. Verify Restaurant has DigitalMenu module entitlement
            var hasDigitalMenu = await _entitlementService.HasModuleAsync(restaurantId, AppModules.DigitalMenu, cancellationToken);
            if (!hasDigitalMenu)
            {
                throw new DomainException("Digital menu is not available for this restaurant.");
            }

            // 4. Fetch Active Categories & Items
            var categories = await _context.MenuCategories
                .AsNoTracking()
                .Include(c => c.Items)
                .IgnoreQueryFilters()
                .Where(c => c.RestaurantId == restaurantId && c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .ToListAsync(cancellationToken);

            var categoryResponses = new List<PublicDigitalMenuCategoryResponse>();

            foreach (var category in categories)
            {
                var activeItems = category.Items
                    .Where(i => i.IsActive)
                    .OrderBy(i => i.DisplayOrder)
                    .ToList();

                var itemResponses = new List<PublicDigitalMenuItemResponse>();
                foreach (var item in activeItems)
                {
                    var itemImageUrl = await ResolveImageUrlAsync(item.Image);
                    itemResponses.Add(new PublicDigitalMenuItemResponse(
                        item.Id,
                        item.Name,
                        item.Description,
                        item.Price,
                        itemImageUrl,
                        item.IsAvailable,
                        item.DisplayOrder
                    ));
                }

                categoryResponses.Add(new PublicDigitalMenuCategoryResponse(
                    category.Id,
                    category.Name,
                    category.Description,
                    category.DisplayOrder,
                    itemResponses
                ));
            }

            return new PublicDigitalMenuResponse(
                restaurantId,
                restaurantName,
                restaurantAddress,
                restaurantPhone,
                restaurantLogo,
                currency,
                categoryResponses,
                Tablo.Application.Menu.MenuThemeResponse.FromRestaurant(await _context.Restaurants.IgnoreQueryFilters()
                    .AsNoTracking().SingleAsync(r => r.Id == restaurantId, cancellationToken))
            );
        }

        private async Task<string?> ResolveImageUrlAsync(string? imageKey)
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
    }
}

