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

        public PlatformAdminService(IApplicationDbContext context, IPasswordHasher passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public async Task<IEnumerable<PlatformRestaurantResponse>> GetRestaurantsAsync(CancellationToken cancellationToken = default)
        {
            var restaurants = await _context.Restaurants
                .IgnoreQueryFilters()
                .Include(r => r.Employees)
                .Include(r => r.Settings)
                .OrderByDescending(r => r.CreatedUtc)
                .ToListAsync(cancellationToken);

            var itemsCountDict = await _context.MenuItems
                .IgnoreQueryFilters()
                .GroupBy(i => i.RestaurantId)
                .Select(g => new { RestaurantId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(k => k.RestaurantId, v => v.Count, cancellationToken);

            var ordersCountDict = await _context.Orders
                .IgnoreQueryFilters()
                .GroupBy(o => o.RestaurantId)
                .Select(g => new { RestaurantId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(k => k.RestaurantId, v => v.Count, cancellationToken);

            return restaurants.Select(r => MapToResponse(r, itemsCountDict, ordersCountDict)).ToList();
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

            await _context.SaveChangesAsync(cancellationToken);

            var itemsCount = await _context.MenuItems.IgnoreQueryFilters().CountAsync(i => i.RestaurantId == id, cancellationToken);
            var ordersCount = await _context.Orders.IgnoreQueryFilters().CountAsync(o => o.RestaurantId == id, cancellationToken);

            return MapToResponse(restaurant, new Dictionary<Guid, int> { { id, itemsCount } }, new Dictionary<Guid, int> { { id, ordersCount } });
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
                restaurant.CreatedUtc,
                hasPaymentConfigured,
                itemsCountDict.GetValueOrDefault(restaurant.Id, 0),
                ordersCountDict.GetValueOrDefault(restaurant.Id, 0)
            );
        }

        public async Task<PlatformDashboardSummary> GetDashboardSummaryAsync(CancellationToken cancellationToken = default)
        {
            var restaurants = await _context.Restaurants.IgnoreQueryFilters().Include(r => r.Employees).ToListAsync(cancellationToken);
            var orders = await _context.Orders.IgnoreQueryFilters()
                .Where(o => o.Status != OrderStatus.PendingPayment && o.Status != OrderStatus.PaymentFailed)
                .Include(o => o.Restaurant).ToListAsync(cancellationToken);
            var today = DateTime.UtcNow.Date;

            var activeRests = restaurants.Count(r => r.IsActive);
            var disabledRests = restaurants.Count(r => !r.IsActive);
            var todayOrders = orders.Where(o => o.CreatedUtc.Date == today).ToList();
            var todayPaid = todayOrders.Where(o => o.Status.ToString() == "Paid" || o.Status.ToString() == "PAID" || o.PaymentStatus.ToString() == "SUCCESS" || o.PaymentStatus.ToString() == "Success" || o.PaymentStatus.ToString() == "Completed" || o.PaymentStatus.ToString() == "COMPLETED").ToList();
            var todayRevenue = todayPaid.Sum(o => o.Total);
            var totalOrders = orders.Count;
            var totalRevenue = orders.Where(o => o.Status.ToString() == "Paid" || o.Status.ToString() == "PAID" || o.PaymentStatus.ToString() == "SUCCESS" || o.PaymentStatus.ToString() == "Success" || o.PaymentStatus.ToString() == "Completed" || o.PaymentStatus.ToString() == "COMPLETED").Sum(o => o.Total);

            var recentRests = restaurants.OrderByDescending(r => r.CreatedUtc).Take(5).Select(r => new PlatformDashboardRestaurantDto(
                r.Id, r.Name, r.Employees.FirstOrDefault()?.Username ?? "N/A", r.CreatedUtc, r.IsActive
            ));

            var recentOrders = orders.OrderByDescending(o => o.CreatedUtc).Take(10).Select(o => new PlatformDashboardOrderDto(
                o.Id, o.OrderNumber, o.Restaurant?.Name ?? "Unknown", o.Total, o.Status.ToString(), o.PaymentStatus.ToString(), o.CreatedUtc
            ));

            return new PlatformDashboardSummary(
                restaurants.Count, activeRests, disabledRests, todayOrders.Count, todayPaid.Count, todayRevenue, totalOrders, totalRevenue, recentRests, recentOrders
            );
        }

        public async Task<IEnumerable<PlatformOrderResponse>> GetPlatformOrdersAsync(CancellationToken cancellationToken = default)
        {
            var orders = await _context.Orders
                .IgnoreQueryFilters()
                .Where(o => o.Status != OrderStatus.PendingPayment && o.Status != OrderStatus.PaymentFailed)
                .Include(o => o.Restaurant)
                .Include(o => o.Items)
                .OrderByDescending(o => o.CreatedUtc)
                .ToListAsync(cancellationToken);

            return orders.Select(o => new PlatformOrderResponse(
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
            ));
        }
    }
}
