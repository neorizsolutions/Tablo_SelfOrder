using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Restaurants;
using Tablo.Domain.Entities;
using Tablo.Domain.Exceptions;

namespace Tablo.Application.Services
{
    public class RestaurantService : IRestaurantService
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentTenant _currentTenant;
        private readonly IStorageService _storageService;
        private readonly IRestaurantEntitlementService _entitlementService;

        public RestaurantService(
            IApplicationDbContext context,
            ICurrentTenant currentTenant,
            IStorageService storageService,
            IRestaurantEntitlementService entitlementService)
        {
            _context = context;
            _currentTenant = currentTenant;
            _storageService = storageService;
            _entitlementService = entitlementService;
        }

        private Guid GetRequiredTenantId()
        {
            if (!_currentTenant.Id.HasValue)
            {
                throw new DomainException("Tenant context is required.");
            }
            return _currentTenant.Id.Value;
        }

        public async Task<RestaurantResponse> GetRestaurantProfileAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var restaurant = await _context.Restaurants
                .FirstOrDefaultAsync(r => r.Id == tenantId, cancellationToken);

            if (restaurant == null)
            {
                throw new KeyNotFoundException("Restaurant profile not found.");
            }

            var logoUrl = await GetImageUrlAsync(restaurant.Logo);

            return new RestaurantResponse(
                restaurant.Id,
                restaurant.Name,
                restaurant.Address,
                restaurant.Phone,
                logoUrl
            );
        }

        public async Task<RestaurantResponse> UpdateRestaurantProfileAsync(UpdateRestaurantRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var restaurant = await _context.Restaurants
                .FirstOrDefaultAsync(r => r.Id == tenantId, cancellationToken);

            if (restaurant == null)
            {
                throw new KeyNotFoundException("Restaurant profile not found.");
            }

            restaurant.Name = request.Name;
            restaurant.Address = request.Address;
            restaurant.Phone = request.Phone;
            
            if (request.Logo != null)
            {
                restaurant.Logo = MenuService.NormalizeImageKey(request.Logo);
            }
            
            restaurant.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            var logoUrl = await GetImageUrlAsync(restaurant.Logo);

            return new RestaurantResponse(
                restaurant.Id,
                restaurant.Name,
                restaurant.Address,
                restaurant.Phone,
                logoUrl
            );
        }

        public async Task<bool> SetOrderingEnabledAsync(bool enabled, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var settings = await _context.RestaurantSettings
                .FirstOrDefaultAsync(s => s.RestaurantId == tenantId, cancellationToken)
                ?? throw new KeyNotFoundException("Restaurant settings not found.");
            settings.OrderingEnabled = enabled;
            settings.LastModifiedUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return settings.OrderingEnabled;
        }

        public async Task<RestaurantSettingsResponse> GetSettingsAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            
            var settings = await _context.RestaurantSettings
                .Include(s => s.Restaurant)
                .FirstOrDefaultAsync(s => s.RestaurantId == tenantId, cancellationToken);

            if (settings == null)
            {
                throw new KeyNotFoundException("Restaurant settings not found.");
            }

            var enabledModules = await _entitlementService.GetEnabledModulesAsync(settings.RestaurantId, cancellationToken);

            return new RestaurantSettingsResponse(
                settings.Id,
                settings.RestaurantId,
                settings.Currency,
                settings.Timezone,
                settings.OrderingEnabled,
                settings.TaxEnabled,
                settings.TaxRate,
                settings.ServiceChargeEnabled,
                settings.ServiceChargeRate,
                settings.Restaurant?.QrToken ?? string.Empty,
                PaymentConfigured: !string.IsNullOrWhiteSpace(settings.PaymentApiKey) && !string.IsNullOrWhiteSpace(settings.PaymentApiSecret),
                PaymentProvider: settings.PaymentProvider,
                EnabledModules: enabledModules
            );
        }

        public async Task<RestaurantSettingsResponse> UpdateSettingsAsync(UpdateRestaurantSettingsRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var settings = await _context.RestaurantSettings
                .Include(s => s.Restaurant)
                .FirstOrDefaultAsync(s => s.RestaurantId == tenantId, cancellationToken);

            if (settings == null)
            {
                throw new KeyNotFoundException("Restaurant settings not found.");
            }

            settings.Currency = request.Currency;
            settings.Timezone = request.Timezone;
            settings.OrderingEnabled = request.OrderingEnabled;
            settings.TaxEnabled = request.TaxEnabled;
            settings.TaxRate = request.TaxRate;
            settings.ServiceChargeEnabled = request.ServiceChargeEnabled;
            settings.ServiceChargeRate = request.ServiceChargeRate;

            // Payment credentials: only update if provided (preserve existing encrypted values if null/empty)
            if (!string.IsNullOrWhiteSpace(request.PaymentProvider))
                settings.PaymentProvider = request.PaymentProvider;
            if (!string.IsNullOrWhiteSpace(request.PaymentApiKey))
                settings.PaymentApiKey = request.PaymentApiKey;
            if (!string.IsNullOrWhiteSpace(request.PaymentApiSecret))
                settings.PaymentApiSecret = request.PaymentApiSecret;
            if (!string.IsNullOrWhiteSpace(request.PaymentWebhookSecret))
                settings.PaymentWebhookSecret = request.PaymentWebhookSecret;

            settings.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            var enabledModules = await _entitlementService.GetEnabledModulesAsync(settings.RestaurantId, cancellationToken);

            return new RestaurantSettingsResponse(
                settings.Id,
                settings.RestaurantId,
                settings.Currency,
                settings.Timezone,
                settings.OrderingEnabled,
                settings.TaxEnabled,
                settings.TaxRate,
                settings.ServiceChargeEnabled,
                settings.ServiceChargeRate,
                settings.Restaurant?.QrToken ?? string.Empty,
                PaymentConfigured: !string.IsNullOrWhiteSpace(settings.PaymentApiKey) && !string.IsNullOrWhiteSpace(settings.PaymentApiSecret),
                PaymentProvider: settings.PaymentProvider,
                EnabledModules: enabledModules
            );
        }

        public async Task<RestaurantResponse> UploadRestaurantLogoAsync(System.IO.Stream fileStream, string fileName, string contentType, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var restaurant = await _context.Restaurants
                .FirstOrDefaultAsync(r => r.Id == tenantId, cancellationToken);

            if (restaurant == null)
            {
                throw new KeyNotFoundException("Restaurant profile not found.");
            }

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = System.IO.Path.GetExtension(fileName).ToLowerInvariant();
            if (!System.Linq.Enumerable.Contains(allowedExtensions, extension))
            {
                throw new DomainException("Unsupported image format. Allowed formats are JPEG, PNG, WebP.");
            }

            if (fileStream.Length > 5 * 1024 * 1024)
            {
                throw new DomainException("Image size exceeds the 5MB limit.");
            }

            var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
            var prefix = $"restaurants/{tenantId}/profile";

            var newImageUrl = await _storageService.UploadFileAsync(fileStream, uniqueFileName, contentType, prefix, cancellationToken);

            var oldImageUrl = restaurant.Logo;
            restaurant.Logo = newImageUrl;
            restaurant.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            if (!string.IsNullOrEmpty(oldImageUrl))
            {
                try
                {
                    await _storageService.DeleteFileAsync(oldImageUrl, cancellationToken);
                }
                catch (Exception)
                {
                    // Log failure but don't fail the request since DB is updated
                }
            }

            var logoUrl = await GetImageUrlAsync(restaurant.Logo);

            return new RestaurantResponse(
                restaurant.Id,
                restaurant.Name,
                restaurant.Address,
                restaurant.Phone,
                logoUrl
            );
        }

        public async Task<RestaurantResponse> RemoveRestaurantLogoAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var restaurant = await _context.Restaurants
                .FirstOrDefaultAsync(r => r.Id == tenantId, cancellationToken);

            if (restaurant == null)
            {
                throw new KeyNotFoundException("Restaurant profile not found.");
            }

            var oldImageUrl = restaurant.Logo;

            var logoUrl = await GetImageUrlAsync(restaurant.Logo);

            if (string.IsNullOrEmpty(oldImageUrl))
            {
                return new RestaurantResponse(
                    restaurant.Id,
                    restaurant.Name,
                    restaurant.Address,
                    restaurant.Phone,
                    logoUrl
                );
            }

            restaurant.Logo = null;
            restaurant.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            try
            {
                await _storageService.DeleteFileAsync(oldImageUrl, cancellationToken);
            }
            catch (Exception)
            {
                // Log failure but don't fail the request
            }

            logoUrl = await GetImageUrlAsync(restaurant.Logo);

            return new RestaurantResponse(
                restaurant.Id,
                restaurant.Name,
                restaurant.Address,
                restaurant.Phone,
                logoUrl
            );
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
    }
}
