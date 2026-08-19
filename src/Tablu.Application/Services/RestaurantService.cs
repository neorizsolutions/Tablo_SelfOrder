using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablu.Application.Common.Interfaces;
using Tablu.Application.Restaurants;
using Tablu.Domain.Entities;
using Tablu.Domain.Exceptions;

namespace Tablu.Application.Services
{
    public class RestaurantService : IRestaurantService
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentTenant _currentTenant;

        public RestaurantService(IApplicationDbContext context, ICurrentTenant currentTenant)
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

        public async Task<RestaurantResponse> GetRestaurantProfileAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var restaurant = await _context.Restaurants
                .FirstOrDefaultAsync(r => r.Id == tenantId, cancellationToken);

            if (restaurant == null)
            {
                throw new KeyNotFoundException("Restaurant profile not found.");
            }

            return new RestaurantResponse(
                restaurant.Id,
                restaurant.Name,
                restaurant.Address,
                restaurant.Phone,
                restaurant.Logo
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
            restaurant.Logo = request.Logo;
            restaurant.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new RestaurantResponse(
                restaurant.Id,
                restaurant.Name,
                restaurant.Address,
                restaurant.Phone,
                restaurant.Logo
            );
        }

        public async Task<RestaurantSettingsResponse> GetSettingsAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            
            // EF global query filters automatically restrict settings to the current tenant,
            // but we explicitly query with FirstOrDefaultAsync on the current tenant ID for safety.
            var settings = await _context.RestaurantSettings
                .FirstOrDefaultAsync(s => s.RestaurantId == tenantId, cancellationToken);

            if (settings == null)
            {
                throw new KeyNotFoundException("Restaurant settings not found.");
            }

            return new RestaurantSettingsResponse(
                settings.Id,
                settings.RestaurantId,
                settings.Currency,
                settings.Timezone,
                settings.OrderingEnabled,
                settings.TaxEnabled,
                settings.TaxRate,
                settings.ServiceChargeEnabled,
                settings.ServiceChargeRate
            );
        }

        public async Task<RestaurantSettingsResponse> UpdateSettingsAsync(UpdateRestaurantSettingsRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var settings = await _context.RestaurantSettings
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
            settings.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new RestaurantSettingsResponse(
                settings.Id,
                settings.RestaurantId,
                settings.Currency,
                settings.Timezone,
                settings.OrderingEnabled,
                settings.TaxEnabled,
                settings.TaxRate,
                settings.ServiceChargeEnabled,
                settings.ServiceChargeRate
            );
        }
    }
}
