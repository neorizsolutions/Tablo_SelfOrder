using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Domain.Common;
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
        private readonly IRestaurantEntitlementService _entitlementService;

        public PlatformAdminService(
            IApplicationDbContext context,
            IPasswordHasher passwordHasher,
            IAuditLogService auditLogService,
            IRestaurantEntitlementService entitlementService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _auditLogService = auditLogService;
            _entitlementService = entitlementService;
        }

        public async Task<Tablo.Application.Common.Models.PagedResponse<PlatformRestaurantResponse>> GetRestaurantsAsync(GetPlatformRestaurantsQuery query, CancellationToken cancellationToken = default)
        {
            var dbQuery = _context.Restaurants
                .IgnoreQueryFilters()
                .Where(r => r.AccessStatus != AccessStatus.Archived)
                .Include(r => r.Employees)
                .Include(r => r.Settings)
                .Include(r => r.Modules)
                .Include(r => r.Plan)
                .AsNoTracking();

            if (query.IsActive.HasValue)
            {
                dbQuery = dbQuery.Where(r => r.IsActive == query.IsActive.Value);
            }

            if (query.AccessStatus.HasValue)
            {
                dbQuery = dbQuery.Where(r => r.AccessStatus == query.AccessStatus.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.ExpiryStatus) && query.ExpiryStatus.ToLower() != "all")
            {
                var now = DateTime.UtcNow;
                var thirtyDays = now.AddDays(30);
                var expiryFilter = query.ExpiryStatus.ToLower().Trim();

                dbQuery = expiryFilter switch
                {
                    "expiring_soon" or "expiring" => dbQuery.Where(r => r.SubscriptionEndUtc.HasValue && r.SubscriptionEndUtc.Value >= now && r.SubscriptionEndUtc.Value <= thirtyDays),
                    "expired" => dbQuery.Where(r => r.SubscriptionEndUtc.HasValue && r.SubscriptionEndUtc.Value < now),
                    "active" => dbQuery.Where(r => r.SubscriptionEndUtc.HasValue && r.SubscriptionEndUtc.Value >= now),
                    "no_plan" => dbQuery.Where(r => !r.PlanId.HasValue),
                    _ => dbQuery
                };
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
                .Include(r => r.Modules)
                .Include(r => r.Plan)
                .FirstOrDefaultAsync(r => r.Id == id && r.AccessStatus != AccessStatus.Archived, cancellationToken);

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

            if (request.AnnualSubscriptionAmount is decimal amount &&
                (amount <= 0 || amount > 9999999999.99m || decimal.Round(amount, 2) != amount))
                throw new DomainException("Enter a valid annual subscription amount.");

            var restaurant = new Restaurant
            {
                Name = request.RestaurantName,
                AnnualSubscriptionAmount = request.AnnualSubscriptionAmount,
                QrToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLower(),
                IsActive = true
            };
            await _context.Restaurants.AddAsync(restaurant, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            // Explicitly provision all standard modules: enable requested modules (or all if not specified)
            var modulesToEnable = new HashSet<string>(
                request.EnabledModules != null && request.EnabledModules.Any()
                    ? request.EnabledModules
                    : AppModules.All,
                StringComparer.OrdinalIgnoreCase
            );

            foreach (var mod in AppModules.All)
            {
                await _context.RestaurantModules.AddAsync(new RestaurantModule
                {
                    RestaurantId = restaurant.Id,
                    ModuleKey = mod,
                    IsEnabled = modulesToEnable.Contains(mod)
                }, cancellationToken);
            }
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

        public async Task SetRenewalDateAsync(Guid id, DateOnly renewalDate, CancellationToken cancellationToken = default)
        {
            if (renewalDate <= DateOnly.FromDateTime(DateTime.UtcNow))
                throw new DomainException("Choose a future renewal date.");

            var restaurant = await _context.Restaurants.IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.Id == id && r.AccessStatus != AccessStatus.Archived, cancellationToken)
                ?? throw new DomainException("Restaurant not found.");

            var previousDate = restaurant.SubscriptionEndUtc ?? restaurant.CreatedUtc.AddYears(1);
            restaurant.SubscriptionEndUtc = renewalDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            await _auditLogService.RecordEventAsync(AuditAction.RestaurantUpdated, id, null,
                $"Renewal date changed from {previousDate:yyyy-MM-dd} to {renewalDate:yyyy-MM-dd}", cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<PlatformRestaurantResponse> UpdateRestaurantAsync(Guid id, UpdatePlatformRestaurantRequest request, CancellationToken cancellationToken = default)
        {
            var restaurant = await _context.Restaurants
                .IgnoreQueryFilters()
                .Include(r => r.Employees)
                .Include(r => r.Settings)
                .Include(r => r.Modules)
                .Include(r => r.Plan)
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

            if (restaurant == null)
                throw new DomainException("Restaurant not found.");

            if (request.EnabledModules is { } requestedModules)
            {
                var desired = requestedModules.ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (desired.Any(key => !AppModules.All.Contains(key, StringComparer.OrdinalIgnoreCase)))
                    throw new DomainException("Unknown restaurant feature.");

                foreach (var (module, prerequisites) in AppModules.Dependencies)
                {
                    if (desired.Contains(module) && prerequisites.Any(key => !desired.Contains(key)))
                        throw new DomainException("Collection Scanner requires Online Ordering.");
                }
            }

            restaurant.Name = request.Name;
            restaurant.Address = request.Address;
            restaurant.Phone = request.Phone;
            restaurant.Logo = request.Logo;
            restaurant.IsActive = request.IsActive;

            if (request.EnabledModules != null)
            {
                await _entitlementService.SetRestaurantModulesAsync(restaurant.Id, request.EnabledModules, cancellationToken);
            }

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
            owner.LastModifiedUtc = DateTime.UtcNow;

            var action = request.IsActive ? AuditAction.RestaurantActivated : AuditAction.RestaurantDeactivated;
            await _auditLogService.RecordEventAsync(action, restaurantId, null, $"Owner account '{owner.Username}' status changed to {(request.IsActive ? "Active" : "Disabled")}", cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateRestaurantAccessStatusAsync(Guid restaurantId, AccessStatus status, string? reason = null, CancellationToken cancellationToken = default)
        {
            var restaurant = await _context.Restaurants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.Id == restaurantId, cancellationToken);

            if (restaurant == null)
            {
                throw new DomainException("Restaurant not found.");
            }

            if (restaurant.AccessStatus == AccessStatus.Archived)
                throw new DomainException("This restaurant has been deleted.");

            if (restaurant.AccessStatus == status && (status != AccessStatus.Active || restaurant.IsActive)) return; // No change

            restaurant.AccessStatus = status;
            if (status == AccessStatus.Archived) restaurant.IsActive = false;
            else if (status == AccessStatus.Active) restaurant.IsActive = true;
            restaurant.LastModifiedUtc = DateTime.UtcNow;

            var action = status == AccessStatus.Active ? AuditAction.RestaurantAccessRestored : AuditAction.RestaurantAccessBlocked;
            await _auditLogService.RecordEventAsync(action, restaurantId, reason, $"Restaurant '{restaurant.Name}' access status changed to {status}", cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
        }

        private static PlatformRestaurantResponse MapToResponse(Restaurant restaurant, Dictionary<Guid, int> itemsCountDict, Dictionary<Guid, int> ordersCountDict)
        {
            var owner = restaurant.Employees.FirstOrDefault(); // Note: Assumes first is owner. Could be refined.
            
            // Do not expose secrets!
            bool hasPaymentConfigured = restaurant.Settings != null && 
                                      !string.IsNullOrEmpty(restaurant.Settings.PaymentApiKey) && 
                                      !string.IsNullOrEmpty(restaurant.Settings.PaymentApiSecret);

            var enabledModules = restaurant.Modules != null && restaurant.Modules.Any()
                ? restaurant.Modules.Where(m => m.IsEnabled).Select(m => m.ModuleKey).ToList()
                : restaurant.CreatedUtc <= AppModules.LegacyCutoffUtc ? AppModules.LegacyDefaultModules.ToList() : new List<string>();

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
                restaurant.AccessStatus,
                enabledModules,
                restaurant.Plan?.Name,
                restaurant.SubscriptionStartUtc,
                restaurant.SubscriptionEndUtc,
                !string.IsNullOrWhiteSpace(restaurant.QrToken),
                restaurant.AnnualSubscriptionAmount,
                restaurant.CustomMenuThemeEnabled
            );
        }

        public async Task<PlatformDashboardSummary> GetDashboardSummaryAsync(CancellationToken cancellationToken = default)
        {
            var totalRestaurants = await _context.Restaurants.IgnoreQueryFilters().CountAsync(cancellationToken);
            var activeRests = await _context.Restaurants.IgnoreQueryFilters().CountAsync(r => r.IsActive, cancellationToken);
            var disabledRests = totalRestaurants - activeRests;
            var blockedRestaurants = await _context.Restaurants.IgnoreQueryFilters().CountAsync(r => r.AccessStatus == AccessStatus.Blocked, cancellationToken);

            var now = DateTime.UtcNow;
            var thirtyDays = now.AddDays(30);
            var expiringSoonSubscriptions = await _context.Restaurants.IgnoreQueryFilters()
                .CountAsync(r => r.SubscriptionEndUtc.HasValue && r.SubscriptionEndUtc.Value >= now && r.SubscriptionEndUtc.Value <= thirtyDays, cancellationToken);
            var expiredSubscriptions = await _context.Restaurants.IgnoreQueryFilters()
                .CountAsync(r => r.SubscriptionEndUtc.HasValue && r.SubscriptionEndUtc.Value < now, cancellationToken);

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
                totalRestaurants, activeRests, disabledRests, todayOrdersCount, todayPaidCount, todayRevenue, totalOrders, totalRevenue, recentRests, recentOrders,
                blockedRestaurants, expiringSoonSubscriptions, expiredSubscriptions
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
    
        public async Task<IReadOnlyList<SubscriptionPlanResponse>> GetPlansAsync(CancellationToken cancellationToken = default)
        {
            var plans = await _context.SubscriptionPlans
                .IgnoreQueryFilters()
                .Include(p => p.Modules)
                .Include(p => p.Restaurants)
                .AsNoTracking()
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Name)
                .ToListAsync(cancellationToken);

            return plans.Select(p => new SubscriptionPlanResponse(
                p.Id,
                p.Name,
                p.Slug,
                p.Description,
                p.AnnualPrice,
                p.Currency,
                p.IsActive,
                p.IsPublic,
                p.IsRecommended,
                p.DisplayOrder,
                p.Modules.Where(m => m.IsEnabled).Select(m => m.ModuleKey).ToList(),
                p.Restaurants.Count,
                p.CreatedUtc
            )).ToList();
        }

        public async Task<SubscriptionPlanResponse> GetPlanByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var plan = await _context.SubscriptionPlans
                .IgnoreQueryFilters()
                .Include(p => p.Modules)
                .Include(p => p.Restaurants)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

            if (plan == null)
            {
                throw new DomainException("Subscription plan not found.");
            }

            return new SubscriptionPlanResponse(
                plan.Id,
                plan.Name,
                plan.Slug,
                plan.Description,
                plan.AnnualPrice,
                plan.Currency,
                plan.IsActive,
                plan.IsPublic,
                plan.IsRecommended,
                plan.DisplayOrder,
                plan.Modules.Where(m => m.IsEnabled).Select(m => m.ModuleKey).ToList(),
                plan.Restaurants.Count,
                plan.CreatedUtc
            );
        }

        public async Task<SubscriptionPlanResponse> CreatePlanAsync(CreateSubscriptionPlanRequest request, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new DomainException("Plan name is required.");
            }

            var modules = new HashSet<string>(request.IncludedModules ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            if (modules.Contains(AppModules.CollectionScanner) && !modules.Contains(AppModules.OnlineOrdering))
            {
                throw new DomainException("Invalid module configuration: Collection Scanner requires Online Ordering to be included.");
            }

            var baseSlug = System.Text.RegularExpressions.Regex.Replace(request.Name.ToLower().Trim(), @"[^a-z0-9]+", "-").Trim('-');
            if (string.IsNullOrWhiteSpace(baseSlug)) baseSlug = "plan-" + Guid.NewGuid().ToString("N").Substring(0, 8);

            var slug = baseSlug;
            int counter = 1;
            while (await _context.SubscriptionPlans.IgnoreQueryFilters().AnyAsync(p => p.Slug == slug, cancellationToken))
            {
                slug = $"{baseSlug}-{counter++}";
            }

            var plan = new SubscriptionPlan
            {
                Name = request.Name.Trim(),
                Slug = slug,
                Description = request.Description?.Trim(),
                AnnualPrice = request.AnnualPrice,
                Currency = string.IsNullOrWhiteSpace(request.Currency) ? "INR" : request.Currency.Trim().ToUpperInvariant(),
                IsActive = request.IsActive,
                IsPublic = request.IsPublic,
                IsRecommended = request.IsRecommended,
                DisplayOrder = request.DisplayOrder
            };

            await _context.SubscriptionPlans.AddAsync(plan, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            foreach (var modKey in AppModules.All)
            {
                await _context.SubscriptionPlanModules.AddAsync(new SubscriptionPlanModule
                {
                    PlanId = plan.Id,
                    ModuleKey = modKey,
                    IsEnabled = modules.Contains(modKey)
                }, cancellationToken);
            }
            await _context.SaveChangesAsync(cancellationToken);

            await _auditLogService.RecordEventAsync(
                AuditAction.PlanCreated,
                null,
                null,
                $"Created subscription plan '{plan.Name}' (Slug: {plan.Slug}) with {modules.Count} modules.",
                cancellationToken
            );
            await _context.SaveChangesAsync(cancellationToken);

            return await GetPlanByIdAsync(plan.Id, cancellationToken);
        }

        public async Task<SubscriptionPlanResponse> UpdatePlanAsync(Guid id, UpdateSubscriptionPlanRequest request, CancellationToken cancellationToken = default)
        {
            var plan = await _context.SubscriptionPlans
                .IgnoreQueryFilters()
                .Include(p => p.Modules)
                .Include(p => p.Restaurants)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

            if (plan == null)
            {
                throw new DomainException("Subscription plan not found.");
            }

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new DomainException("Plan name is required.");
            }

            var modules = new HashSet<string>(request.IncludedModules ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            if (modules.Contains(AppModules.CollectionScanner) && !modules.Contains(AppModules.OnlineOrdering))
            {
                throw new DomainException("Invalid module configuration: Collection Scanner requires Online Ordering to be included.");
            }

            plan.Name = request.Name.Trim();
            plan.Description = request.Description?.Trim();
            plan.AnnualPrice = request.AnnualPrice;
            plan.Currency = string.IsNullOrWhiteSpace(request.Currency) ? "INR" : request.Currency.Trim().ToUpperInvariant();
            plan.IsActive = request.IsActive;
            plan.IsPublic = request.IsPublic;
            plan.IsRecommended = request.IsRecommended;
            plan.DisplayOrder = request.DisplayOrder;
            plan.LastModifiedUtc = DateTime.UtcNow;

            var existingMap = plan.Modules.ToDictionary(m => m.ModuleKey, StringComparer.OrdinalIgnoreCase);
            foreach (var modKey in AppModules.All)
            {
                var shouldEnable = modules.Contains(modKey);
                if (existingMap.TryGetValue(modKey, out var existingModule))
                {
                    existingModule.IsEnabled = shouldEnable;
                }
                else
                {
                    await _context.SubscriptionPlanModules.AddAsync(new SubscriptionPlanModule
                    {
                        PlanId = plan.Id,
                        ModuleKey = modKey,
                        IsEnabled = shouldEnable
                    }, cancellationToken);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            await _auditLogService.RecordEventAsync(
                AuditAction.PlanUpdated,
                null,
                null,
                $"Updated subscription plan '{plan.Name}' (ID: {plan.Id}).",
                cancellationToken
            );
            await _context.SaveChangesAsync(cancellationToken);

            return await GetPlanByIdAsync(plan.Id, cancellationToken);
        }

        public async Task TogglePlanStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
        {
            var plan = await _context.SubscriptionPlans
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

            if (plan == null)
            {
                throw new DomainException("Subscription plan not found.");
            }

            plan.IsActive = isActive;
            plan.LastModifiedUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            await _auditLogService.RecordEventAsync(
                AuditAction.PlanStatusChanged,
                null,
                null,
                $"Plan '{plan.Name}' status changed to {(isActive ? "Active" : "Archived/Inactive")}.",
                cancellationToken
            );
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<RestaurantSubscriptionDetailsDto> GetRestaurantSubscriptionAsync(Guid restaurantId, CancellationToken cancellationToken = default)
        {
            return await _entitlementService.GetRestaurantSubscriptionDetailsAsync(restaurantId, cancellationToken);
        }

        public async Task<RestaurantSubscriptionDetailsDto> AssignRestaurantPlanAsync(Guid restaurantId, AssignRestaurantPlanRequest request, CancellationToken cancellationToken = default)
        {
            await _entitlementService.AssignPlanAndOverridesAsync(
                restaurantId,
                request.PlanId,
                request.SubscriptionStartUtc,
                request.SubscriptionEndUtc,
                request.ModuleOverrides,
                cancellationToken
            );

            return await _entitlementService.GetRestaurantSubscriptionDetailsAsync(restaurantId, cancellationToken);
        }

        public async Task<PlanImpactSummaryResponse> GetPlanImpactSummaryAsync(Guid planId, IEnumerable<string> proposedModules, CancellationToken cancellationToken = default)
        {
            return await _entitlementService.GetPlanImpactSummaryAsync(planId, proposedModules, cancellationToken);
        }

        public async Task<int> ApplyPlanChangesToAssignedRestaurantsAsync(Guid planId, CancellationToken cancellationToken = default)
        {
            return await _entitlementService.ApplyPlanChangesToAssignedRestaurantsAsync(planId, cancellationToken);
        }

        public async Task<IReadOnlyList<PublicPlanResponse>> GetPublicPlansAsync(CancellationToken cancellationToken = default)
        {
            var plans = await _context.SubscriptionPlans
                .IgnoreQueryFilters()
                .Include(p => p.Modules)
                .AsNoTracking()
                .Where(p => p.IsActive && p.IsPublic)
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Name)
                .ToListAsync(cancellationToken);

            return plans.Select(p => new PublicPlanResponse(
                p.Id,
                p.Name,
                p.Slug,
                p.Description,
                p.AnnualPrice,
                p.Currency,
                p.IsRecommended,
                p.DisplayOrder,
                p.Modules.Where(m => m.IsEnabled).Select(m => m.ModuleKey).ToList()
            )).ToList();
        }
}
}
