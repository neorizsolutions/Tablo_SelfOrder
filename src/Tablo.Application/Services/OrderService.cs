using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Common.Models;
using Tablo.Application.Orders;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;

namespace Tablo.Application.Services
{
    public class OrderService : IOrderService
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentTenant _currentTenant;
        private readonly IInventoryNotifier _inventoryNotifier;
        private readonly IStorageService _storageService;
        private readonly IRestaurantEntitlementService? _entitlementService;

        public OrderService(IApplicationDbContext context, ICurrentTenant currentTenant, IInventoryNotifier inventoryNotifier, IStorageService storageService, IRestaurantEntitlementService? entitlementService = null)
        {
            _context = context;
            _currentTenant = currentTenant;
            _inventoryNotifier = inventoryNotifier;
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

        private async Task<Order> CreateOrderInternalAsync(
            Guid tenantId,
            Guid? tableId,
            IEnumerable<CreateOrderItemRequest> items,
            string? idempotencyToken,
            string? customerName,
            string? customerPhone,
            FulfillmentType? fulfillmentType,
            CancellationToken cancellationToken)
        {
            if (fulfillmentType is not (null or FulfillmentType.DineIn or FulfillmentType.Pickup))
                throw new DomainException("Select dine in or takeaway.");

            // Fetch Restaurant settings for taxes & charges
            var settings = await _context.RestaurantSettings
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.RestaurantId == tenantId, cancellationToken);

            var settingsRestaurant = await _context.Restaurants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.Id == tenantId, cancellationToken);
            var restaurantName = settingsRestaurant?.Name ?? "Restaurant";

            // 1. Idempotency Check
            if (!string.IsNullOrWhiteSpace(idempotencyToken))
            {
                var existingOrder = await _context.Orders
                    .Include(o => o.Items)
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(o => o.RestaurantId == tenantId && o.IdempotencyToken == idempotencyToken, cancellationToken);

                if (existingOrder != null)
                {
                    return existingOrder;
                }
            }

            // 2. Validate Table
            if (tableId.HasValue)
            {
                var table = await _context.RestaurantTables
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(t => t.Id == tableId.Value && t.RestaurantId == tenantId, cancellationToken);

                if (table == null)
                {
                    throw new DomainException("Invalid table selection. The table must belong to the same restaurant.");
                }

                if (!table.IsActive)
                {
                    throw new DomainException("The selected table is inactive.");
                }
            }

            // 3. Normalize and check empty order
            if (items == null || !items.Any())
            {
                throw new DomainException("Order must contain at least one item.");
            }

            var normalizedItems = items
                .Select(i => new {
                    i.MenuItemId,
                    i.Quantity,
                    ModifierIds = i.ModifierIds != null ? i.ModifierIds.OrderBy(id => id).ToList() : new List<Guid>()
                })
                .GroupBy(i => new { i.MenuItemId, ModifierKey = string.Join(",", i.ModifierIds) })
                .Select(g => new {
                    g.Key.MenuItemId,
                    Quantity = g.Sum(x => x.Quantity),
                    ModifierIds = g.First().ModifierIds
                })
                .ToList();

            // 4. Validate Menu Items and load prices/names authoritatively
            var menuItemIds = normalizedItems.Select(ni => ni.MenuItemId).ToList();
            var menuItems = await _context.MenuItems
                .Include(mi => mi.Category)
                .IgnoreQueryFilters()
                .Where(mi => menuItemIds.Contains(mi.Id) && mi.RestaurantId == tenantId)
                .ToListAsync(cancellationToken);

            // Reject order if any requested item does not exist in this tenant's menu
            if (menuItems.Count < menuItemIds.Distinct().Count())
            {
                throw new DomainException("One or more selected menu items are invalid or belong to a different restaurant.");
            }

            var stockTrackedItemIds = menuItems.Where(m => m.StockTrackingEnabled).Select(m => m.Id).ToList();
            var preCheckReservations = new Dictionary<Guid, int>();
            if (stockTrackedItemIds.Any())
            {
                var reservations = await _context.StockReservations
                    .AsNoTracking()
                    .Where(r => stockTrackedItemIds.Contains(r.MenuItemId) && r.ExpiresAtUtc > DateTime.UtcNow)
                    .GroupBy(r => r.MenuItemId)
                    .Select(g => new { MenuItemId = g.Key, Quantity = g.Sum(r => r.Quantity) })
                    .ToListAsync(cancellationToken);
                preCheckReservations = reservations.ToDictionary(r => r.MenuItemId, r => r.Quantity);
            }

            // Validate active & available status on all items
            foreach (var menuItem in menuItems)
            {
                if (!menuItem.IsActive)
                {
                    throw new DomainException($"Menu item '{menuItem.Name}' is inactive.");
                }
                if (!menuItem.IsAvailable)
                {
                    throw new DomainException($"Menu item '{menuItem.Name}' is currently unavailable.");
                }
                if (menuItem.Category == null || !menuItem.Category.IsActive)
                {
                    throw new DomainException($"Menu item '{menuItem.Name}' belongs to an inactive or invalid category.");
                }

                if (menuItem.StockTrackingEnabled)
                {
                    var quantityRequested = normalizedItems.Where(ni => ni.MenuItemId == menuItem.Id).Sum(ni => ni.Quantity);
                    // NOTE: The definitive stock availability check (with row-level locking)
                    // occurs inside the transaction below. This pre-check is a fast-fail to
                    // give better error messages before opening a transaction.
                    var activeReservations = preCheckReservations.GetValueOrDefault(menuItem.Id, 0);

                    var availableStock = (menuItem.StockQuantity ?? 0) - activeReservations;

                    if (availableStock < quantityRequested)
                    {
                        throw new DomainException($"Not enough stock for '{menuItem.Name}'. Only {availableStock} left.");
                    }
                }
            }

            // 4.5 Batch Load Modifiers to eliminate N+1
            var allRequiredModifierIds = normalizedItems
                .SelectMany(ni => ni.ModifierIds)
                .Distinct()
                .ToList();

            Dictionary<Guid, MenuItemModifier> modifierLookup = new();
            if (allRequiredModifierIds.Any())
            {
                var allModifiers = await _context.MenuItemModifiers
                    .AsNoTracking()
                    .IgnoreQueryFilters()
                    .Where(m => allRequiredModifierIds.Contains(m.Id) && m.IsActive)
                    .ToListAsync(cancellationToken);

                modifierLookup = allModifiers.ToDictionary(m => m.Id);
            }

            decimal subtotal = 0.00m;
            var orderItems = new List<OrderItem>();

            foreach (var normalizedItem in normalizedItems)
            {
                var menuItem = menuItems.First(mi => mi.Id == normalizedItem.MenuItemId);
                decimal basePrice = menuItem.Price;
                decimal modifiersTotal = 0.00m;

                var selectedModifiersList = new List<MenuItemModifier>();

                if (normalizedItem.ModifierIds.Any())
                {
                    var modifiers = new List<MenuItemModifier>();
                    // Iterate only distinct IDs to mimic EF Core 'Contains' (IN clause) behavior.
                    // This ensures that if there are duplicates in ModifierIds, modifiers.Count
                    // will be strictly less than normalizedItem.ModifierIds.Count, failing validation.
                    foreach (var modId in normalizedItem.ModifierIds.Distinct())
                    {
                        if (modifierLookup.TryGetValue(modId, out var mod) && mod.MenuItemId == menuItem.Id)
                        {
                            modifiers.Add(mod);
                        }
                    }

                    if (modifiers.Count < normalizedItem.ModifierIds.Count)
                    {
                        throw new DomainException($"One or more selected customizations for item '{menuItem.Name}' are invalid or inactive.");
                    }

                    selectedModifiersList.AddRange(modifiers);
                    modifiersTotal = selectedModifiersList.Sum(m => m.Price);
                }

                decimal unitPriceSnapshot = basePrice + modifiersTotal;
                decimal lineTotal = unitPriceSnapshot * normalizedItem.Quantity;

                subtotal += lineTotal;

                var selectedModifiersJson = selectedModifiersList.Count > 0 
                    ? JsonSerializer.Serialize(selectedModifiersList.Select(m => new { m.Name, m.Price })) 
                    : null;

                orderItems.Add(new OrderItem
                {
                    MenuItemId = menuItem.Id,
                    ItemName = menuItem.Name,
                    UnitPrice = unitPriceSnapshot,
                    Quantity = normalizedItem.Quantity,
                    LineTotal = lineTotal,
                    SelectedModifiersJson = selectedModifiersJson,
                    RestaurantId = tenantId
                });
            }

            // 5. Calculate taxes and service charges
            decimal taxRate = settings?.TaxEnabled == true ? settings.TaxRate : 0.00m;
            decimal tax = subtotal * (taxRate / 100.00m);

            decimal serviceChargeRate = settings?.ServiceChargeEnabled == true ? settings.ServiceChargeRate : 0.00m;
            decimal serviceCharge = subtotal * (serviceChargeRate / 100.00m);

            decimal total = subtotal + tax + serviceCharge;

            // Rounding Policy: Persisted values are rounded to 2 decimal places using MidpointRounding.AwayFromZero to match currency precision.
            subtotal = Math.Round(subtotal, 2, MidpointRounding.AwayFromZero);
            tax = Math.Round(tax, 2, MidpointRounding.AwayFromZero);
            serviceCharge = Math.Round(serviceCharge, 2, MidpointRounding.AwayFromZero);
            total = Math.Round(total, 2, MidpointRounding.AwayFromZero);

            // 6. Generate order sequential number ORD-XXXX
            var orderCount = await _context.Orders
                .IgnoreQueryFilters()
                .CountAsync(o => o.RestaurantId == tenantId, cancellationToken);
            var orderNumber = $"ORD-{1001 + orderCount}";

            var order = new Order
            {
                OrderNumber = orderNumber,
                PublicOrderToken = Guid.NewGuid().ToString("N"),
                Status = OrderStatus.PendingPayment,
                Subtotal = subtotal,
                Discount = 0.00m,
                Tax = tax,
                ServiceCharge = serviceCharge,
                Total = total,
                RestaurantId = tenantId,
                RestaurantTableId = tableId,
                Channel = tableId.HasValue ? OrderChannel.DineIn : OrderChannel.SelfService,
                FulfillmentType = fulfillmentType ?? (tableId.HasValue ? FulfillmentType.DineIn : FulfillmentType.Pickup),
                PaymentStatus = PaymentStatus.Pending,
                IdempotencyToken = idempotencyToken,
                CustomerName = customerName,
                CustomerPhone = customerPhone,
                Items = orderItems
            };

            try
            {
                // Use a Serializable transaction so that concurrent reservations for the same
                // stock-tracked item are detected by PostgreSQL and one will receive a
                // serialization failure rather than both succeeding (preventing overselling).
                if (_context is DbContext efContext)
                {
                    var hasTrackedItems = normalizedItems.Any(ni =>
                        menuItems.First(m => m.Id == ni.MenuItemId).StockTrackingEnabled);

                    if (hasTrackedItems)
                    {
                        var db = efContext.Database;
                        var strategy = db.CreateExecutionStrategy();
                        await strategy.ExecuteAsync(async () =>
                        {
                            using var txn = await db.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
                            try
                            {
                                // Acquire explicit row-level locks on stock-tracked menu items to strictly serialize concurrent checkouts
                                // In PostgreSQL Serializable/RepeatableRead, we must actually UPDATE the row to trigger 
                                // a serialization failure (SQLSTATE 40001) for blocked concurrent transactions.
                                foreach (var menuItem in menuItems.Where(m => m.StockTrackingEnabled).OrderBy(m => m.Id))
                                {
                                    await efContext.Database.ExecuteSqlRawAsync(
                                        "UPDATE menu_items SET \"StockQuantity\" = \"StockQuantity\" WHERE \"Id\" = {0}", 
                                        menuItem.Id);
                                }

                                // Re-validate stock inside the serializable transaction to catch races
                                var txnReservations = new Dictionary<Guid, int>();
                                if (stockTrackedItemIds.Any())
                                {
                                    var reservations = await _context.StockReservations
                                        .Where(r => stockTrackedItemIds.Contains(r.MenuItemId) && r.ExpiresAtUtc > DateTime.UtcNow)
                                        .GroupBy(r => r.MenuItemId)
                                        .Select(g => new { MenuItemId = g.Key, Quantity = g.Sum(r => r.Quantity) })
                                        .ToListAsync(cancellationToken);
                                    txnReservations = reservations.ToDictionary(r => r.MenuItemId, r => r.Quantity);
                                }

                                foreach (var menuItem in menuItems.Where(m => m.StockTrackingEnabled))
                                {
                                    var quantityRequested = normalizedItems.Where(ni => ni.MenuItemId == menuItem.Id).Sum(ni => ni.Quantity);
                                    var activeReservationsInTxn = txnReservations.GetValueOrDefault(menuItem.Id, 0);
                                    
                                    Console.WriteLine($"[DEBUG-OrderService] Item {menuItem.Name} - Requested: {quantityRequested}, ActiveRes: {activeReservationsInTxn}, Stock: {menuItem.StockQuantity}");

                                    var availableStockInTxn = (menuItem.StockQuantity ?? 0) - activeReservationsInTxn;
                                    if (availableStockInTxn < quantityRequested)
                                    {
                                        Console.WriteLine($"[DEBUG-OrderService] DomainException THROWN! available {availableStockInTxn} < req {quantityRequested}");
                                        throw new DomainException($"Not enough stock for '{menuItem.Name}'. Only {availableStockInTxn} left.");
                                    }
                                }

                                await _context.Orders.AddAsync(order, cancellationToken);

                                // Add reservations
                                foreach (var normalizedItem in normalizedItems)
                                {
                                    var menuItem = menuItems.First(mi => mi.Id == normalizedItem.MenuItemId);
                                    if (menuItem.StockTrackingEnabled)
                                    {
                                        _context.StockReservations.Add(new StockReservation
                                        {
                                            MenuItemId = menuItem.Id,
                                            OrderId = order.Id,
                                            Quantity = normalizedItem.Quantity,
                                            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5)
                                        });
                                    }
                                }

                                await _context.SaveChangesAsync(cancellationToken);
                                await txn.CommitAsync(cancellationToken);
                            }
                            catch (Exception ex)
                            {
                                await txn.RollbackAsync(cancellationToken);
                                
                                // Check if this is a PostgreSQL serialization failure (SQLSTATE 40001)
                                // This happens when our explicit UPDATE lock detects a concurrent checkout
                                if (ex.GetType().Name == "PostgresException" && ex.GetType().GetProperty("SqlState")?.GetValue(ex) as string == "40001")
                                {
                                    throw new DomainException("Due to high demand, some items in your order were just reserved by another customer. Please review your cart and try again.");
                                }
                                throw;
                            }
                        });
                    }
                    else
                    {
                        await _context.Orders.AddAsync(order, cancellationToken);
                        await _context.SaveChangesAsync(cancellationToken);
                    }
                }
                else
                {
                    await _context.Orders.AddAsync(order, cancellationToken);

                    // Add reservations
                    foreach (var normalizedItem in normalizedItems)
                    {
                        var menuItem = menuItems.First(mi => mi.Id == normalizedItem.MenuItemId);
                        if (menuItem.StockTrackingEnabled)
                        {
                            _context.StockReservations.Add(new StockReservation
                            {
                                MenuItemId = menuItem.Id,
                                OrderId = order.Id,
                                Quantity = normalizedItem.Quantity,
                                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5)
                            });
                        }
                    }

                    await _context.SaveChangesAsync(cancellationToken);
                }
            }
            catch (DbUpdateException) when (!string.IsNullOrWhiteSpace(idempotencyToken))
            {
                if (_context is DbContext dbContext)
                {
                    dbContext.Entry(order).State = EntityState.Detached;
                }

                var existingOrder = await _context.Orders
                    .Include(o => o.Items)
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(o => o.RestaurantId == tenantId && o.IdempotencyToken == idempotencyToken, cancellationToken);

                if (existingOrder != null)
                {
                    return existingOrder;
                }
                throw;
            }

            // SignalR broadcast of authoritative availability for stock-tracked items
            // This runs strictly outside the database transaction, after a successful commit.
            var postTxnReservations = new Dictionary<Guid, List<Tablo.Application.Common.Models.PendingReservation>>();
            if (stockTrackedItemIds.Any())
            {
                var allPending = await _context.StockReservations
                    .AsNoTracking()
                    .Where(r => stockTrackedItemIds.Contains(r.MenuItemId) && r.ExpiresAtUtc > DateTime.UtcNow)
                    .Select(r => new { r.MenuItemId, Pending = new Tablo.Application.Common.Models.PendingReservation(r.Quantity, r.ExpiresAtUtc) })
                    .ToListAsync(cancellationToken);
                
                postTxnReservations = allPending
                    .GroupBy(x => x.MenuItemId)
                    .ToDictionary(g => g.Key, g => g.Select(x => x.Pending).ToList());
            }

            foreach (var normalizedItem in normalizedItems)
            {
                var menuItem = menuItems.First(mi => mi.Id == normalizedItem.MenuItemId);
                if (menuItem.StockTrackingEnabled)
                {
                    var activeReservationsQuery = postTxnReservations.GetValueOrDefault(menuItem.Id) ?? new List<Tablo.Application.Common.Models.PendingReservation>();

                    var activeReservationsCount = activeReservationsQuery.Sum(r => r.Quantity);
                    var availableStock = (menuItem.StockQuantity ?? 0) - activeReservationsCount;
                    await _inventoryNotifier.NotifyAvailabilityChangedAsync(tenantId, menuItem.Id, availableStock, activeReservationsQuery);
                }
            }

            return order;
        }

        public async Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var order = await CreateOrderInternalAsync(tenantId, request.TableId, request.Items, null, null, null, null, cancellationToken);
            return MapToResponse(order);
        }

        public async Task<PublicOrderResponse> CreatePublicOrderAsync(CreatePublicOrderRequest request, CancellationToken cancellationToken = default)
        {
            // 1. Try to resolve as a Restaurant Common QR
            var restaurant = await _context.Restaurants
                .Include(r => r.Settings)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.QrToken == request.QrToken, cancellationToken);

            Guid restaurantId;
            Guid? tableId = null;
            string restaurantName;
            string? tableNumber = null;
            bool orderingEnabled = false;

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
                orderingEnabled = restaurant.Settings?.OrderingEnabled == true;

                if (_entitlementService != null)
                {
                    var hasOrdering = await _entitlementService.HasModuleAsync(restaurantId, Tablo.Domain.Common.AppModules.OnlineOrdering, cancellationToken);
                    if (!hasOrdering)
                    {
                        throw new DomainException("Online ordering is not enabled for this restaurant.");
                    }
                }
            }
            else
            {
                // 2. Try to resolve as a Table QR
                var table = await _context.RestaurantTables
                    .Include(t => t.Restaurant)
                    .ThenInclude(r => r.Settings)
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(t => t.QrToken == request.QrToken, cancellationToken);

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
                tableId = table.Id;
                restaurantName = table.Restaurant.Name;
                tableNumber = table.TableNumber;
                orderingEnabled = table.Restaurant.Settings?.OrderingEnabled == true;
            }

            if (!orderingEnabled)
            {
                throw new DomainException("Online ordering is currently unavailable.");
            }

            var order = await CreateOrderInternalAsync(restaurantId, tableId, request.Items, request.IdempotencyToken, request.CustomerName, request.CustomerPhone, request.FulfillmentType, cancellationToken);
 
            return await MapPublicResponseAsync(order, restaurantName, tableNumber, cancellationToken);
        }

        public async Task<PublicOrderResponse> GetPublicOrderAsync(string publicOrderToken, CancellationToken cancellationToken = default)
        {
            var order = await _context.Orders
                .Include(o => o.Items)
                .Include(o => o.Table)
                .Include(o => o.Restaurant)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.PublicOrderToken == publicOrderToken, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            return await MapPublicResponseAsync(order, order.Restaurant.Name, order.Table?.TableNumber, cancellationToken);
        }

        public async Task<Guid> GetOrderIdByPublicTokenAsync(string publicOrderToken, CancellationToken cancellationToken = default)
        {
            var order = await _context.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.PublicOrderToken == publicOrderToken, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            return order.Id;
        }

        private async Task<PublicOrderResponse> MapPublicResponseAsync(Order order, string restaurantName, string? tableNumber, CancellationToken cancellationToken)
        {
            var maxExpiry = await _context.StockReservations
                .Where(r => r.OrderId == order.Id)
                .OrderByDescending(r => r.ExpiresAtUtc)
                .Select(r => (DateTime?)r.ExpiresAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            return new PublicOrderResponse(
                order.OrderNumber,
                restaurantName,
                tableNumber,
                order.Status.ToString().ToUpper(),
                order.Subtotal,
                order.Discount,
                order.Tax,
                order.ServiceCharge,
                order.Total,
                order.Items.Select(i => new PublicOrderItemResponse(i.ItemName, i.UnitPrice, i.Quantity, i.LineTotal)),
                order.CreatedUtc,
                order.PublicOrderToken,
                order.CustomerName,
                order.CustomerPhone,
                OrderId: order.Id,
                ReservationExpiresAtUtc: maxExpiry
            );
        }

        public async Task<PagedResponse<OrderResponse>> GetOrdersAsync(PagedRequest request, CancellationToken cancellationToken = default, System.DateOnly? date = null, System.DateTimeOffset? startUtc = null, System.DateTimeOffset? endUtc = null)
        {
            var tenantId = GetRequiredTenantId();
            var query = _context.Orders
                .Include(o => o.Items)
                .Where(o => o.RestaurantId == tenantId && (o.Channel == OrderChannel.Counter || (o.Status != OrderStatus.PendingPayment && o.Status != OrderStatus.PaymentFailed)));

            if (startUtc.HasValue != endUtc.HasValue || (startUtc.HasValue && startUtc >= endUtc))
                throw new DomainException("Select a valid start and end date.");
            if (date.HasValue && startUtc.HasValue)
                throw new DomainException("Use either a single date or a date range.");
            if (startUtc.HasValue && endUtc.HasValue)
            {
                var rangeStart = startUtc.Value.UtcDateTime;
                var rangeEnd = endUtc.Value.UtcDateTime;
                query = query.Where(o => o.CreatedUtc >= rangeStart && o.CreatedUtc < rangeEnd);
            }

            if (date is { } day)
            {
                var dayStart = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var dayEnd = dayStart.AddDays(1);
                query = query.Where(o => o.CreatedUtc >= dayStart && o.CreatedUtc < dayEnd);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var orders = await query
                .OrderByDescending(o => o.CreatedUtc)
                .ThenByDescending(o => o.Id)
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(cancellationToken);

            return new PagedResponse<OrderResponse>(
                orders.Select(o => MapToResponse(o)),
                totalCount,
                request.Page,
                request.PageSize
            );
        }

        public async Task<OrderResponse> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id && o.RestaurantId == tenantId, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            return MapToResponse(order);
        }

        public async Task<OrderResponse> GetOrderByPublicTokenForScannerAsync(string publicOrderToken, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            
            var order = await _context.Orders
                .Include(o => o.Items)
                .Include(o => o.Restaurant)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.PublicOrderToken == publicOrderToken, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            if (order.RestaurantId != tenantId)
            {
                throw new UnauthorizedAccessException("This barcode belongs to a different restaurant.");
            }

            if (order.Status != OrderStatus.Paid)
            {
                throw new DomainException($"Order cannot be treated as paid. Current status: {order.Status}");
            }

            string? logoUrl = null;
            if (!string.IsNullOrEmpty(order.Restaurant?.Logo))
            {
                if (order.Restaurant.Logo.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || order.Restaurant.Logo.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || order.Restaurant.Logo.StartsWith("/"))
                {
                    logoUrl = order.Restaurant.Logo;
                }
                else
                {
                    logoUrl = await _storageService.GetPresignedUrlAsync(order.Restaurant.Logo, TimeSpan.FromHours(1));
                }
            }

            return MapToResponse(order, logoUrl);
        }
        public async Task<OrderResponse> ProcessBillByPublicTokenAsync(string publicOrderToken, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            
            var order = await _context.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.PublicOrderToken == publicOrderToken, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            if (order.RestaurantId != tenantId)
            {
                throw new UnauthorizedAccessException("This barcode belongs to a different restaurant.");
            }

            if (order.Status != OrderStatus.Paid)
            {
                throw new DomainException($"Order cannot be treated as paid. Current status: {order.Status}");
            }

            if (order.BillProcessed)
            {
                throw new ConflictException("Bill already processed.");
            }

            var rowsAffected = await _context.Orders
                .IgnoreQueryFilters()
                .Where(o => o.Id == order.Id && o.BillProcessed == false && o.Status == OrderStatus.Paid)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.BillProcessed, true)
                    .SetProperty(x => x.BillProcessedAtUtc, DateTime.UtcNow)
                    .SetProperty(x => x.LastModifiedUtc, DateTime.UtcNow), cancellationToken);

            if (rowsAffected == 0)
            {
                throw new ConflictException("Bill already processed or order state changed.");
            }
            
            // Re-fetch the updated order with items for the response, bypassing change tracker to see DB changes
            var updatedOrder = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .Include(o => o.Restaurant)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.Id == order.Id, cancellationToken);

            string? logoUrl = null;
            if (!string.IsNullOrEmpty(updatedOrder?.Restaurant?.Logo))
            {
                if (updatedOrder.Restaurant.Logo.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || updatedOrder.Restaurant.Logo.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || updatedOrder.Restaurant.Logo.StartsWith("/"))
                {
                    logoUrl = updatedOrder.Restaurant.Logo;
                }
                else
                {
                    logoUrl = await _storageService.GetPresignedUrlAsync(updatedOrder.Restaurant.Logo, TimeSpan.FromHours(1));
                }
            }

            return MapToResponse(updatedOrder!, logoUrl);
        }

        public async Task<OrderResponse> CancelOrderAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id && o.RestaurantId == tenantId, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            var db = _context as DbContext;
            using var txn = db != null ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
            if (db != null && db.Database.IsRelational())
            {
                await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE orders SET \"LastModifiedUtc\" = \"LastModifiedUtc\" WHERE \"Id\" = {id} AND \"RestaurantId\" = {tenantId}", cancellationToken);
                await db.Entry(order).ReloadAsync(cancellationToken);
            }
            order.Cancel();
            var restoredItems = new List<MenuItem>();
            if (order.Channel == OrderChannel.Counter)
            {
                var itemIds = order.Items.Select(i => i.MenuItemId).Distinct().OrderBy(i => i).ToList();
                foreach (var itemId in itemIds)
                {
                    if (db != null && db.Database.IsRelational())
                        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE menu_items SET \"StockQuantity\" = \"StockQuantity\" WHERE \"Id\" = {itemId} AND \"RestaurantId\" = {tenantId}", cancellationToken);
                    var item = await _context.MenuItems.FirstOrDefaultAsync(m => m.Id == itemId && m.RestaurantId == tenantId, cancellationToken);
                    if (item == null) continue;
                    if (db != null && db.Database.IsRelational()) await db.Entry(item).ReloadAsync(cancellationToken);
                    if (!item.StockTrackingEnabled) continue;
                    item.StockQuantity = (item.StockQuantity ?? 0) + order.Items.Where(i => i.MenuItemId == itemId).Sum(i => i.Quantity);
                    restoredItems.Add(item);
                }
            }
            await _context.SaveChangesAsync(cancellationToken);
            if (txn != null) await txn.CommitAsync(cancellationToken);
            foreach (var item in restoredItems)
            {
                var reservations = await _context.StockReservations.Where(r => r.MenuItemId == item.Id && r.ExpiresAtUtc > DateTime.UtcNow)
                    .Select(r => new Tablo.Application.Common.Models.PendingReservation(r.Quantity, r.ExpiresAtUtc)).ToListAsync(cancellationToken);
                await _inventoryNotifier.NotifyAvailabilityChangedAsync(tenantId, item.Id, Math.Max(0, (item.StockQuantity ?? 0) - reservations.Sum(r => r.Quantity)), reservations);
            }

            return MapToResponse(order);
        }

        private OrderResponse MapToResponse(Order order, string? restaurantLogoUrl = null)
        {
            return new OrderResponse(
                order.Id,
                order.OrderNumber,
                order.Status.ToString().ToUpper(),
                order.Subtotal,
                order.Discount,
                order.Tax,
                order.ServiceCharge,
                order.Total,
                order.RestaurantId,
                order.RestaurantTableId,
                order.Channel.ToString().ToUpper(),
                order.FulfillmentType.ToString().ToUpper(),
                order.PaymentStatus.ToString().ToUpper(),
                order.Items.Select(i => new OrderItemResponse(i.Id, i.MenuItemId, i.ItemName, i.UnitPrice, i.Quantity, i.LineTotal, i.SelectedModifiersJson)),
                order.CreatedUtc,
                order.PublicOrderToken,
                order.CustomerName,
                order.CustomerPhone,
                order.BillProcessed,
                order.BillProcessedAtUtc,
                order.Restaurant?.Name,
                order.Restaurant?.Address,
                order.Restaurant?.Phone,
                restaurantLogoUrl
            );
        }

        public async Task ReleasePublicReservationAsync(string publicOrderToken, CancellationToken cancellationToken = default)
        {
            if (_context is not DbContext efContext)
            {
                throw new InvalidOperationException("DbContext is required for transactions.");
            }

            var strategy = efContext.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                using var txn = await efContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);

                var order = await _context.Orders
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(o => o.PublicOrderToken == publicOrderToken, cancellationToken);

                if (order == null)
                {
                    throw new KeyNotFoundException("Order not found.");
                }

                if (order.Status == OrderStatus.Paid || order.Status == OrderStatus.Cancelled)
                {
                    throw new ConflictException($"Cannot release reservation. Order is already {order.Status}.");
                }

                var reservations = await _context.StockReservations
                    .IgnoreQueryFilters()
                    .Where(r => r.OrderId == order.Id && r.ExpiresAtUtc > DateTime.UtcNow)
                    .ToListAsync(cancellationToken);

                if (!reservations.Any())
                {
                    return;
                }

                // Explicit row locks to prevent race conditions with payment processing
                var distinctMenuItemIds = reservations.Select(r => r.MenuItemId).Distinct().ToList();
                foreach (var menuItemId in distinctMenuItemIds.OrderBy(id => id))
                {
                    await efContext.Database.ExecuteSqlRawAsync(
                        "UPDATE menu_items SET \"StockQuantity\" = \"StockQuantity\" WHERE \"Id\" = {0}",
                        menuItemId);
                }

                foreach (var reservation in reservations)
                {
                    reservation.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
                    reservation.LastModifiedUtc = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync(cancellationToken);
                await txn.CommitAsync(cancellationToken);

                var menuItemsForBroadcast = await _context.MenuItems
                    .IgnoreQueryFilters()
                    .Where(m => distinctMenuItemIds.Contains(m.Id) && m.StockTrackingEnabled)
                    .ToListAsync(cancellationToken);

                foreach (var menuItem in menuItemsForBroadcast)
                {
                    var activeReservationsQuery = await _context.StockReservations
                        .Where(r => r.MenuItemId == menuItem.Id && r.ExpiresAtUtc > DateTime.UtcNow)
                        .Select(r => new Tablo.Application.Common.Models.PendingReservation(r.Quantity, r.ExpiresAtUtc))
                        .ToListAsync(cancellationToken);

                    var activeReservationsCount = activeReservationsQuery.Sum(r => r.Quantity);
                    var availableStock = (menuItem.StockQuantity ?? 0) - activeReservationsCount;
                    await _inventoryNotifier.NotifyAvailabilityChangedAsync(order.RestaurantId, menuItem.Id, availableStock, activeReservationsQuery);
                }
            });
        }
    }
}
