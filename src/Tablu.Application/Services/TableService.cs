using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablu.Application.Common.Interfaces;
using Tablu.Application.Tables;
using Tablu.Domain.Entities;
using Tablu.Domain.Exceptions;

namespace Tablu.Application.Services
{
    public class TableService : ITableService
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentTenant _currentTenant;

        public TableService(IApplicationDbContext context, ICurrentTenant currentTenant)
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

        private string GenerateSecureQrToken()
        {
            var bytes = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return Convert.ToHexString(bytes).ToLower();
        }

        public async Task<TableResponse> CreateTableAsync(CreateTableRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();

            // Validate uniqueness of TableNumber in this restaurant
            var exists = await _context.RestaurantTables
                .AnyAsync(t => t.RestaurantId == tenantId && t.TableNumber == request.TableNumber, cancellationToken);

            if (exists)
            {
                throw new DomainException($"A table with number '{request.TableNumber}' already exists.");
            }

            var table = new RestaurantTable
            {
                TableNumber = request.TableNumber,
                IsActive = request.IsActive,
                RestaurantId = tenantId,
                QrToken = GenerateSecureQrToken()
            };

            await _context.RestaurantTables.AddAsync(table, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return new TableResponse(table.Id, table.RestaurantId, table.TableNumber, table.IsActive, table.QrToken);
        }

        public async Task<IEnumerable<TableResponse>> GetTablesAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var tables = await _context.RestaurantTables
                .Where(t => t.RestaurantId == tenantId)
                .OrderBy(t => t.TableNumber)
                .ToListAsync(cancellationToken);

            return tables.Select(t => new TableResponse(t.Id, t.RestaurantId, t.TableNumber, t.IsActive, t.QrToken));
        }

        public async Task<TableResponse> GetTableByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var table = await _context.RestaurantTables
                .FirstOrDefaultAsync(t => t.Id == id && t.RestaurantId == tenantId, cancellationToken);

            if (table == null)
            {
                throw new KeyNotFoundException("Table not found.");
            }

            return new TableResponse(table.Id, table.RestaurantId, table.TableNumber, table.IsActive, table.QrToken);
        }

        public async Task<TableResponse> UpdateTableAsync(Guid id, UpdateTableRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var table = await _context.RestaurantTables
                .FirstOrDefaultAsync(t => t.Id == id && t.RestaurantId == tenantId, cancellationToken);

            if (table == null)
            {
                throw new KeyNotFoundException("Table not found.");
            }

            // Validate uniqueness if number changes
            if (table.TableNumber != request.TableNumber)
            {
                var exists = await _context.RestaurantTables
                    .AnyAsync(t => t.RestaurantId == tenantId && t.TableNumber == request.TableNumber, cancellationToken);

                if (exists)
                {
                    throw new DomainException($"A table with number '{request.TableNumber}' already exists.");
                }
            }

            table.TableNumber = request.TableNumber;
            table.IsActive = request.IsActive;
            table.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new TableResponse(table.Id, table.RestaurantId, table.TableNumber, table.IsActive, table.QrToken);
        }

        public async Task<TableResponse> ActivateTableAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var table = await _context.RestaurantTables
                .FirstOrDefaultAsync(t => t.Id == id && t.RestaurantId == tenantId, cancellationToken);

            if (table == null)
            {
                throw new KeyNotFoundException("Table not found.");
            }

            table.IsActive = true;
            table.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new TableResponse(table.Id, table.RestaurantId, table.TableNumber, table.IsActive, table.QrToken);
        }

        public async Task<TableResponse> DeactivateTableAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var table = await _context.RestaurantTables
                .FirstOrDefaultAsync(t => t.Id == id && t.RestaurantId == tenantId, cancellationToken);

            if (table == null)
            {
                throw new KeyNotFoundException("Table not found.");
            }

            table.IsActive = false;
            table.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new TableResponse(table.Id, table.RestaurantId, table.TableNumber, table.IsActive, table.QrToken);
        }

        public async Task DeleteTableAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var table = await _context.RestaurantTables
                .FirstOrDefaultAsync(t => t.Id == id && t.RestaurantId == tenantId, cancellationToken);

            if (table == null)
            {
                throw new KeyNotFoundException("Table not found.");
            }

            _context.RestaurantTables.Remove(table);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<TableResponse> RegenerateQrTokenAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var table = await _context.RestaurantTables
                .FirstOrDefaultAsync(t => t.Id == id && t.RestaurantId == tenantId, cancellationToken);

            if (table == null)
            {
                throw new KeyNotFoundException("Table not found.");
            }

            table.QrToken = GenerateSecureQrToken();
            table.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new TableResponse(table.Id, table.RestaurantId, table.TableNumber, table.IsActive, table.QrToken);
        }

        public async Task<QrResolutionResponse> ResolveQrTokenAsync(string qrToken, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(qrToken))
            {
                throw new DomainException("QR token cannot be empty.");
            }

            // QR resolution is customer-facing and bypasses current tenant scope
            var table = await _context.RestaurantTables
                .IgnoreQueryFilters()
                .Include(t => t.Restaurant)
                .FirstOrDefaultAsync(t => t.QrToken == qrToken, cancellationToken);

            if (table == null)
            {
                throw new KeyNotFoundException("Table not found or invalid QR token.");
            }

            if (!table.IsActive)
            {
                throw new DomainException("This table is currently inactive.");
            }

            var settings = await _context.RestaurantSettings
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.RestaurantId == table.RestaurantId, cancellationToken);

            if (settings == null || !settings.OrderingEnabled)
            {
                throw new DomainException("Ordering is currently disabled for this restaurant.");
            }

            return new QrResolutionResponse(
                table.Restaurant.Name,
                table.TableNumber,
                settings.OrderingEnabled
            );
        }
    }
}
