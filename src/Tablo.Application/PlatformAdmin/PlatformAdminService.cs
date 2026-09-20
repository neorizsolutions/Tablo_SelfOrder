using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;

namespace Tablo.Application.PlatformAdmin
{
    public class PlatformAdminService : IPlatformAdminService
    {
        private readonly IApplicationDbContext _context;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IAuditLogService _auditLogService;

        public PlatformAdminService(IApplicationDbContext context, IPasswordHasher passwordHasher, IAuditLogService auditLogService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _auditLogService = auditLogService;
        }

        public async Task<Tablo.Application.Common.Models.PagedResponse<PlatformRestaurantResponse>> GetRestaurantsAsync(GetPlatformRestaurantsQuery query, CancellationToken cancellationToken = default)
        {
            var dbQuery = _context.Restaurants
                .IgnoreQueryFilters()
                .Include(r => r.Employees)
                .Include(r => r.Settings)
                .AsNoTracking();

            if (query.IsActive.HasValue)
            {
                dbQuery = dbQuery.Where(r => r.IsActive == query.IsActive.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var searchTerm = query.Search.ToLower();
                dbQuery = dbQuery.Where(r => r.Name.ToLower().Contains(searchTerm) || 
                                             r.Employees.Any(e => e.Email.ToLower().Contains(searchTerm) || e.Username.ToLower().Contains(searchTerm)));
            }

            var totalCount = await dbQuery.CountAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(query.SortBy))
            {
                var sortDirection = query.SortDirection?.ToLower() == "asc" ? "asc" : "desc";
                var sortBy = query.SortBy.ToLower();
                
                dbQuery = sortBy switch
                {
                    "name" => sortDirection == "asc" ? dbQuery.OrderBy(r => r.Name) : dbQuery.OrderByDescending(r => r.Name),
                    "createdat" => sortDirection == "asc" ? dbQuery.OrderBy(r => r.CreatedUtc) : dbQuery.OrderByDescending(r => r.CreatedUtc),
                    "isactive" => sortDirection == "asc" ? dbQuery.OrderBy(r => r.IsActive) : dbQuery.OrderByDescending(r => r.IsActive),
                    _ => dbQuery.OrderByDescending(r => r.CreatedUtc)
                };
            }
            else
            {
                dbQuery = dbQuery.OrderByDescending(r => r.CreatedUtc);
            }

            var restaurants = await dbQuery
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            var restaurantIds = restaurants.Select(r => r.Id).ToList();

            var itemsCountDict = new Dictionary<Guid, int>();
            var ordersCountDict = new Dictionary<Guid, int>();

            if (restaurantIds.Any())
            {
                itemsCountDict = await _context.MenuItems
                    .IgnoreQueryFilters()
                    .Where(i => restaurantIds.Contains(i.RestaurantId))
                    .GroupBy(i => i.RestaurantId)
                    .Select(g => new { RestaurantId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(k => k.RestaurantId, v => v.Count, cancellationToken);

                ordersCountDict = await _context.Orders
                    .IgnoreQueryFilters()
                    .Where(o => restaurantIds.Contains(o.RestaurantId))
                    .GroupBy(o => o.RestaurantId)
                    .Select(g => new { RestaurantId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(k => k.RestaurantId, v => v.Count, cancellationToken);
            }

            var items = restaurants.Select(r => MapToResponse(r, itemsCountDict, ordersCountDict)).ToList();

            return new Tablo.Application.Common.Models.PagedResponse<PlatformRestaurantResponse>(items, totalCount, query.Page, query.PageSize);
        }

        public async Task<PlatformRestaurantResponse> GetRestaurantByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var restaurant = await _context.Restaurants
                .IgnoreQueryFilters()
                .Include(r => r.Employees)
                .Include(r => r.Settings)
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

            if (restaurant == null)
                throw new DomainException("Restaurant not found.");

            var itemsCount = await _context.MenuItems.IgnoreQueryFilters().CountAsync(i => i.RestaurantId == id, cancellationToken);
            var ordersCount = await _context.Orders.IgnoreQueryFilters().CountAsync(o => o.RestaurantId == id, cancellationToken);

            var itemsDict = new Dictionary<Guid, int> { { id, itemsCount } };
            var ordersDict = new Dictionary<Guid, int> { { id, ordersCount } };

            return MapToResponse(restaurant, itemsDict, ordersDict);
        }

        public async Task<PlatformRestaurantResponse> CreateRestaurantAsync(CreatePlatformRestaurantRequest request, CancellationToken cancellationToken = default)
        {
            var exists = await _context.Employees.IgnoreQueryFilters().AnyAsync(e => e.Email == request.OwnerEmail || e.Username == request.OwnerUsername, cancellationToken);
            if (exists)
            {
                throw new DomainException("Username or Email is already taken by another account.");
            }

            var restaurant = new Restaurant
            {
                Name = request.RestaurantName,
                QrToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLower(),
                IsActive = true
            };
            await _context.Restaurants.AddAsync(restaurant, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            var settings = new RestaurantSettings
            {
                RestaurantId = restaurant.Id,
                Currency = "INR",
                Timezone = "UTC"
            };
            await _context.RestaurantSettings.AddAsync(settings, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            var ownerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "RestaurantOwner" && r.RestaurantId == null, cancellationToken);
            if (ownerRole == null)
            {
                throw new DomainException("Default roles are not seeded.");
            }

            var employee = new Employee
            {
                Username = request.OwnerUsername,
                Email = request.OwnerEmail,
                PasswordHash = _passwordHasher.HashPassword(request.OwnerPassword),
                RestaurantId = restaurant.Id,
                RoleId = ownerRole.Id,
                IsActive = true
            };
            await _context.Employees.AddAsync(employee, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            await _auditLogService.RecordEventAsync(AuditAction.RestaurantCreated, restaurant.Id, null, $"Restaurant '{restaurant.Name}' created", cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return await GetRestaurantByIdAsync(restaurant.Id, cancellationToken);
        }

        public async Task<PlatformRestaurantResponse> UpdateRestaurantAsync(Guid id, UpdatePlatformRestaurantRequest request, CancellationToken cancellationToken = default)
        {
            var restaurant = await _context.Restaurants
                .IgnoreQueryFilters()
                .Include(r => r.Employees)
                .Include(r => r.Settings)
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

            if (restaurant == null)
                throw new DomainException("Restaurant not found.");

            restaurant.Name = request.Name;
            restaurant.Address = request.Address;
            restaurant.Phone = request.Phone;
            restaurant.Logo = request.Logo;
            restaurant.IsActive = request.IsActive;

            await _auditLogService.RecordEventAsync(AuditAction.RestaurantUpdated, restaurant.Id, null, $"Restaurant '{restaurant.Name}' updated", cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            var itemsCount = await _context.MenuItems.IgnoreQueryFilters().CountAsync(i => i.RestaurantId == id, cancellationToken);
            var ordersCount = await _context.Orders.IgnoreQueryFilters().CountAsync(o => o.RestaurantId == id, cancellationToken);

            return MapToResponse(restaurant, new Dictionary<Guid, int> { { id, itemsCount } }, new Dictionary<Guid, int> { { id, ordersCount } });
        }

        public async Task UpdateOwnerStatusAsync(Guid restaurantId, UpdateOwnerStatusRequest request, CancellationToken cancellationToken = default)
        {
            var owner = await _context.Employees
                .IgnoreQueryFilters()
                .Include(e => e.Role)
                .FirstOrDefaultAsync(e => e.RestaurantId == restaurantId && e.Role != null && e.Role.Name == "RestaurantOwner", cancellationToken);

            if (owner == null)
            {
                throw new DomainException("Owner account not found for this restaurant.");
            }

            if (owner.IsActive == request.IsActive) return; // No change

            owner.IsActive = request.IsActive;
            
            var action = request.IsActive ? AuditAction.RestaurantActivated : AuditAction.RestaurantDeactivated;
            await _auditLogService.RecordEventAsync(action, restaurantId, null, $"Owner account status changed to {request.IsActive}", cancellationToken);
            
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateRestaurantAccessStatusAsync(Guid restaurantId, Tablo.Domain.Enums.AccessStatus status, CancellationToken cancellationToken = default)
        {
            var restaurant = await _context.Restaurants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.Id == restaurantId, cancellationToken);

            if (restaurant == null)
            {
                throw new DomainException("Restaurant not found.");
            }

            if (restaurant.AccessStatus == status) return; // No change

            restaurant.AccessStatus = status;

            var action = status == Tablo.Domain.Enums.AccessStatus.Blocked ? AuditAction.RestaurantAccessBlocked : AuditAction.RestaurantAccessRestored;
            await _auditLogService.RecordEventAsync(action, restaurantId, null, $"Access status changed to {status}", cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
        }



        private static PlatformRestaurantResponse MapToResponse(Restaurant restaurant, Dictionary<Guid, int> itemsCountDict, Dictionary<Guid, int> ordersCountDict)
        {
            var owner = restaurant.Employees.FirstOrDefault(); // Note: Assumes first is owner. Could be refined.
            
            // Do not expose secrets!
            bool hasPaymentConfigured = restaurant.Settings != null && 
                                      !string.IsNullOrEmpty(restaurant.Settings.PaymentApiKey) && 
                                      !string.IsNullOrEmpty(restaurant.Settings.PaymentApiSecret);

            return new PlatformRestaurantResponse(
                restaurant.Id,
                restaurant.Name,
                restaurant.Address,
                restaurant.Phone,
                restaurant.Logo,
                restaurant.IsActive,
                owner?.Username ?? "N/A",
                owner?.Email ?? "N/A",
                owner?.IsActive ?? false,
                restaurant.CreatedUtc,
                hasPaymentConfigured,
                itemsCountDict.GetValueOrDefault(restaurant.Id, 0),
                ordersCountDict.GetValueOrDefault(restaurant.Id, 0),
                restaurant.AccessStatus
            );
        }

        public async Task<PlatformDashboardSummary> GetDashboardSummaryAsync(CancellationToken cancellationToken = default)
        {
            var totalRestaurants = await _context.Restaurants.IgnoreQueryFilters().CountAsync(cancellationToken);
            var activeRests = await _context.Restaurants.IgnoreQueryFilters().CountAsync(r => r.IsActive, cancellationToken);
            var disabledRests = totalRestaurants - activeRests;

            var today = DateTime.UtcNow.Date;

            // Total orders (excluding pending/failed)
            var validOrdersQuery = _context.Orders.IgnoreQueryFilters()
                .Where(o => o.Status != OrderStatus.PendingPayment && o.Status != OrderStatus.PaymentFailed);

            var totalOrders = await validOrdersQuery.CountAsync(cancellationToken);
            var totalRevenue = await validOrdersQuery
                .Where(o => o.Status == OrderStatus.Paid || o.PaymentStatus == PaymentStatus.Paid)
                .SumAsync(o => o.Total, cancellationToken);

            var todayOrdersQuery = validOrdersQuery.Where(o => o.CreatedUtc >= today);
            var todayOrdersCount = await todayOrdersQuery.CountAsync(cancellationToken);
            
            var todayPaidQuery = todayOrdersQuery.Where(o => o.Status == OrderStatus.Paid || o.PaymentStatus == PaymentStatus.Paid);
            var todayPaidCount = await todayPaidQuery.CountAsync(cancellationToken);
            var todayRevenue = await todayPaidQuery.SumAsync(o => o.Total, cancellationToken);

            var recentRests = await _context.Restaurants.IgnoreQueryFilters()
                .Include(r => r.Employees)
                .OrderByDescending(r => r.CreatedUtc)
                .Take(5)
                .Select(r => new PlatformDashboardRestaurantDto(
                    r.Id, 
                    r.Name, 
                    r.Employees.FirstOrDefault() != null ? r.Employees.FirstOrDefault()!.Username : "N/A", 
                    r.CreatedUtc, 
                    r.IsActive,
                    r.AccessStatus
                ))
                .ToListAsync(cancellationToken);

            var recentOrders = await validOrdersQuery
                .Include(o => o.Restaurant)
                .OrderByDescending(o => o.CreatedUtc)
                .Take(10)
                .Select(o => new PlatformDashboardOrderDto(
                    o.Id, 
                    o.OrderNumber, 
                    o.Restaurant != null ? o.Restaurant.Name : "Unknown", 
                    o.Total, 
                    o.Status.ToString(), 
                    o.PaymentStatus.ToString(), 
                    o.CreatedUtc
                ))
                .ToListAsync(cancellationToken);

            return new PlatformDashboardSummary(
                totalRestaurants, activeRests, disabledRests, todayOrdersCount, todayPaidCount, todayRevenue, totalOrders, totalRevenue, recentRests, recentOrders
            );
        }

        public async Task<Tablo.Application.Common.Models.PagedResponse<PlatformOrderResponse>> GetPlatformOrdersAsync(GetPlatformOrdersQuery query, CancellationToken cancellationToken = default)
        {
            var dbQuery = _context.Orders
                .IgnoreQueryFilters()
                .Where(o => o.Status != OrderStatus.PendingPayment && o.Status != OrderStatus.PaymentFailed)
                .Include(o => o.Restaurant)
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var searchTerm = query.Search.ToLower();
                dbQuery = dbQuery.Where(o => 
                    o.OrderNumber.ToLower().Contains(searchTerm) || 
                    (o.Restaurant != null && o.Restaurant.Name.ToLower().Contains(searchTerm)) ||
                    (o.CustomerName != null && o.CustomerName.ToLower().Contains(searchTerm)));
            }

            if (!string.IsNullOrWhiteSpace(query.Status) && query.Status != "ALL")
            {
                if (Enum.TryParse<OrderStatus>(query.Status, true, out var parsedStatus))
                {
                    dbQuery = dbQuery.Where(o => o.Status == parsedStatus);
                }
            }

            if (!string.IsNullOrWhiteSpace(query.PaymentStatus) && query.PaymentStatus != "ALL")
            {
                if (Enum.TryParse<PaymentStatus>(query.PaymentStatus, true, out var parsedPaymentStatus))
                {
                    dbQuery = dbQuery.Where(o => o.PaymentStatus == parsedPaymentStatus);
                }
            }

            var totalCount = await dbQuery.CountAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(query.SortBy))
            {
                var sortDirection = query.SortDirection?.ToLower() == "asc" ? "asc" : "desc";
                var sortBy = query.SortBy.ToLower();
                
                dbQuery = sortBy switch
                {
                    "ordernumber" => sortDirection == "asc" ? dbQuery.OrderBy(o => o.OrderNumber) : dbQuery.OrderByDescending(o => o.OrderNumber),
                    "createdutc" => sortDirection == "asc" ? dbQuery.OrderBy(o => o.CreatedUtc) : dbQuery.OrderByDescending(o => o.CreatedUtc),
                    "total" => sortDirection == "asc" ? dbQuery.OrderBy(o => o.Total) : dbQuery.OrderByDescending(o => o.Total),
                    _ => dbQuery.OrderByDescending(o => o.CreatedUtc)
                };
            }
            else
            {
                dbQuery = dbQuery.OrderByDescending(o => o.CreatedUtc);
            }

            var orders = await dbQuery
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Include(o => o.Items)
                .ToListAsync(cancellationToken);

            var items = orders.Select(o => new PlatformOrderResponse(
                o.Id,
                o.OrderNumber,
                o.Status.ToString(),
                o.Subtotal,
                o.Discount,
                o.Tax,
                o.ServiceCharge,
                o.Total,
                o.RestaurantId,
                o.Restaurant?.Name ?? "Unknown",
                o.RestaurantTableId,
                o.Channel.ToString(),
                o.FulfillmentType.ToString(),
                o.PaymentStatus.ToString(),
                o.Items.Select(oi => new PlatformOrderItemResponse(
                    oi.Id,
                    oi.MenuItemId,
                    oi.ItemName,
                    oi.UnitPrice,
                    oi.Quantity,
                    oi.LineTotal
                )),
                o.CreatedUtc,
                o.PublicOrderToken,
                o.CustomerName,
                o.CustomerPhone,
                o.BillProcessed,
                o.BillProcessedAtUtc
            )).ToList();

            return new Tablo.Application.Common.Models.PagedResponse<PlatformOrderResponse>(items, totalCount, query.Page, query.PageSize);
        }
    }
}
