using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Tables;
using Tablo.Domain.Exceptions;

namespace Tablo.Application.Services
{
    public class TableService : ITableService
    {
        private readonly IApplicationDbContext _context;

        public TableService(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<QrResolutionResponse> ResolveQrTokenAsync(string qrToken, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(qrToken))
            {
                throw new DomainException("QR token cannot be empty.");
            }

            // 1. Try to resolve as a Restaurant Common QR
            var restaurant = await _context.Restaurants
                .Include(r => r.Settings)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.QrToken == qrToken, cancellationToken);

            if (restaurant != null)
            {
                var settings = restaurant.Settings;
                if (settings == null)
                {
                    settings = await _context.RestaurantSettings
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(s => s.RestaurantId == restaurant.Id, cancellationToken);
                }

                if (settings == null || !settings.OrderingEnabled)
                {
                    throw new DomainException("Ordering is currently disabled for this restaurant.");
                }

                return new QrResolutionResponse(
                    restaurant.Name,
                    null,
                    settings.OrderingEnabled
                );
            }

            // 2. Try to resolve as a Table QR
            var table = await _context.RestaurantTables
                .IgnoreQueryFilters()
                .Include(t => t.Restaurant)
                .FirstOrDefaultAsync(t => t.QrToken == qrToken, cancellationToken);

            if (table == null)
            {
                throw new KeyNotFoundException("Restaurant or Table not found for the provided QR token.");
            }

            if (!table.IsActive)
            {
                throw new DomainException("This table is currently inactive.");
            }

            var tableSettings = await _context.RestaurantSettings
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.RestaurantId == table.RestaurantId, cancellationToken);

            if (tableSettings == null || !tableSettings.OrderingEnabled)
            {
                throw new DomainException("Ordering is currently disabled for this restaurant.");
            }

            return new QrResolutionResponse(
                table.Restaurant.Name,
                table.TableNumber,
                tableSettings.OrderingEnabled
            );
        }
    }
}
