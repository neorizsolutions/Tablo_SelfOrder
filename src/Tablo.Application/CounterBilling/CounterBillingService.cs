using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Common.Models;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;

namespace Tablo.Application.CounterBilling
{
    public class CounterBillingService : ICounterBillingService
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentTenant _currentTenant;
        private readonly ICurrentUser _currentUser;
        private readonly IInventoryNotifier _inventoryNotifier;
        private readonly IStorageService _storageService;

        public CounterBillingService(
            IApplicationDbContext context,
            ICurrentTenant currentTenant,
            ICurrentUser currentUser,
            IInventoryNotifier inventoryNotifier,
            IStorageService storageService)
        {
            _context = context;
            _currentTenant = currentTenant;
            _currentUser = currentUser;
            _inventoryNotifier = inventoryNotifier;
            _storageService = storageService;
        }

        private Guid GetRequiredTenantId()
        {
            if (!_currentTenant.Id.HasValue || _currentTenant.Id.Value == Guid.Empty)
            {
                throw new DomainException("Tenant context is required.");
            }
            return _currentTenant.Id.Value;
        }

        public async Task<CounterMenuResponse> GetCounterMenuAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();

            var restaurant = await _context.Restaurants
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == tenantId, cancellationToken);

            var settings = await _context.RestaurantSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.RestaurantId == tenantId, cancellationToken);

            var categories = await _context.MenuCategories
                .AsNoTracking()
                .Where(c => c.RestaurantId == tenantId && c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .ToListAsync(cancellationToken);

            var categoryIds = categories.Select(c => c.Id).ToList();

            var items = await _context.MenuItems
                .Include(i => i.Modifiers.Where(m => m.IsActive))
                .AsNoTracking()
                .Where(i => i.RestaurantId == tenantId && i.IsActive && categoryIds.Contains(i.MenuCategoryId))
                .OrderBy(i => i.DisplayOrder)
                .ToListAsync(cancellationToken);

            // Compute active reservations for items that track stock
            var stockTrackedItemIds = items.Where(i => i.StockTrackingEnabled).Select(i => i.Id).ToList();
            var reservations = new Dictionary<Guid, int>();
            if (stockTrackedItemIds.Any())
            {
                reservations = await _context.StockReservations
                    .AsNoTracking()
                    .Where(r => stockTrackedItemIds.Contains(r.MenuItemId) && r.ExpiresAtUtc > DateTime.UtcNow)
                    .GroupBy(r => r.MenuItemId)
                    .Select(g => new { MenuItemId = g.Key, Quantity = g.Sum(r => r.Quantity) })
                    .ToDictionaryAsync(r => r.MenuItemId, r => r.Quantity, cancellationToken);
            }

            var imageUrls = new Dictionary<Guid, string?>();
            foreach (var item in items)
            {
                imageUrls[item.Id] = string.IsNullOrWhiteSpace(item.Image)
                    ? null
                    : await _storageService.GetPresignedUrlAsync(item.Image, TimeSpan.FromHours(1), cancellationToken);
            }

            var categoryDtos = categories.Select(cat => new CounterCategoryDto
            {
                Id = cat.Id,
                Name = cat.Name,
                DisplayOrder = cat.DisplayOrder,
                Items = items
                    .Where(i => i.MenuCategoryId == cat.Id)
                    .Select(i =>
                    {
                        int activeRes = reservations.GetValueOrDefault(i.Id, 0);
                        int? available = i.StockTrackingEnabled
                            ? Math.Max(0, (i.StockQuantity ?? 0) - activeRes)
                            : null;

                        return new CounterItemDto
                        {
                            Id = i.Id,
                            Name = i.Name,
                            Description = i.Description,
                            Price = i.Price,
                            ImageUrl = imageUrls[i.Id],
                            IsAvailable = i.IsAvailable,
                            StockTrackingEnabled = i.StockTrackingEnabled,
                            StockQuantity = i.StockQuantity,
                            AvailableStock = available,
                            DisplayOrder = i.DisplayOrder,
                            Modifiers = i.Modifiers.Select(m => new CounterModifierDto
                            {
                                Id = m.Id,
                                Name = m.Name,
                                Price = m.Price,
                                IsActive = m.IsActive
                            }).ToList()
                        };
                    }).ToList()
            }).ToList();

            return new CounterMenuResponse
            {
                RestaurantName = restaurant?.Name ?? "Restaurant",
                Currency = settings?.Currency ?? "INR",
                TaxRate = settings?.TaxRate ?? 0.00m,
                TaxEnabled = settings?.TaxEnabled ?? false,
                ServiceChargeRate = settings?.ServiceChargeRate ?? 0.00m,
                ServiceChargeEnabled = settings?.ServiceChargeEnabled ?? false,
                Categories = categoryDtos
            };
        }

        public async Task<CounterBillResponse> SubmitCounterBillAsync(SubmitCounterBillRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var cashierId = _currentUser.Id;
            var cashierName = _currentUser.Username ?? "Staff";

            if (request == null || request.Items == null || !request.Items.Any())
            {
                throw new DomainException("Order must contain at least one item.");
            }

            if (request.FulfillmentType is not (null or FulfillmentType.DineIn or FulfillmentType.Pickup))
                throw new DomainException("Select dine in or takeaway.");

            if (request.Items.Any(i => i.Quantity <= 0))
            {
                throw new DomainException("Item quantities must be greater than zero.");
            }

            if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
            {
                throw new DomainException("Idempotency key is required.");
            }

            // 1. Calculate deterministic idempotency payload hash
            var payloadHash = ComputePayloadHash(request);

            // 2. Check if an order already exists for this idempotency key
            var existingOrder = await _context.Orders
                .Include(o => o.Items)
                .Include(o => o.Payments)
                .Include(o => o.Restaurant)
                .Include(o => o.Cashier)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.RestaurantId == tenantId && o.IdempotencyToken == request.IdempotencyKey, cancellationToken);

            if (existingOrder != null)
            {
                if (existingOrder.IdempotencyPayloadHash == payloadHash)
                {
                    // Safe retry: return original completed bill
                    return MapToBillResponse(existingOrder);
                }

                // Reusing idempotency key with different contents is strictly rejected
                throw new DomainException("Idempotency key has already been used for an order with different details.");
            }

            // 3. Load Restaurant & Settings
            var restaurant = await _context.Restaurants
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == tenantId, cancellationToken);

            if (restaurant == null)
            {
                throw new DomainException("Restaurant not found.");
            }

            var settings = await _context.RestaurantSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.RestaurantId == tenantId, cancellationToken);

            var currency = settings?.Currency ?? "INR";

            // 4. Load & Validate Menu Items
            var requestedItemIds = request.Items.Select(i => i.MenuItemId).Distinct().ToList();
            var menuItems = await _context.MenuItems
                .Include(m => m.Category)
                .Include(m => m.Modifiers)
                .Where(m => requestedItemIds.Contains(m.Id) && m.RestaurantId == tenantId)
                .ToListAsync(cancellationToken);

            if (menuItems.Count != requestedItemIds.Count)
            {
                throw new DomainException("One or more selected menu items do not exist or belong to another restaurant.");
            }

            foreach (var mi in menuItems)
            {
                if (!mi.IsActive || !mi.IsAvailable)
                {
                    throw new DomainException($"Menu item '{mi.Name}' is currently unavailable.");
                }
                if (mi.Category == null || !mi.Category.IsActive)
                {
                    throw new DomainException($"Menu item '{mi.Name}' belongs to an inactive category.");
                }
            }

            // 5. Calculate line items, modifiers, subtotal
            decimal subtotal = 0.00m;
            var orderItems = new List<OrderItem>();
            var itemDetailResponses = new List<CounterBillItemDetailResponse>();

            foreach (var reqItem in request.Items)
            {
                var menuItem = menuItems.First(m => m.Id == reqItem.MenuItemId);
                decimal basePrice = menuItem.Price;
                decimal modifiersTotal = 0.00m;

                var selectedModifiers = new List<MenuItemModifier>();
                if (reqItem.ModifierIds != null && reqItem.ModifierIds.Any())
                {
                    var validModifierMap = menuItem.Modifiers.ToDictionary(m => m.Id);
                    foreach (var modId in reqItem.ModifierIds)
                    {
                        if (!validModifierMap.TryGetValue(modId, out var mod) || !mod.IsActive)
                        {
                            throw new DomainException($"Invalid or inactive modifier selected for '{menuItem.Name}'.");
                        }
                        selectedModifiers.Add(mod);
                    }
                    modifiersTotal = selectedModifiers.Sum(m => m.Price);
                }

                decimal unitPrice = basePrice + modifiersTotal;
                decimal lineTotal = Math.Round(unitPrice * reqItem.Quantity, 2, MidpointRounding.AwayFromZero);
                subtotal += lineTotal;

                var modifiersJson = selectedModifiers.Count > 0
                    ? JsonSerializer.Serialize(selectedModifiers.Select(m => new { m.Name, m.Price }))
                    : null;

                orderItems.Add(new OrderItem
                {
                    MenuItemId = menuItem.Id,
                    ItemName = menuItem.Name,
                    UnitPrice = unitPrice,
                    Quantity = reqItem.Quantity,
                    LineTotal = lineTotal,
                    SelectedModifiersJson = modifiersJson,
                    RestaurantId = tenantId
                });

                itemDetailResponses.Add(new CounterBillItemDetailResponse
                {
                    MenuItemId = menuItem.Id,
                    ItemName = menuItem.Name,
                    UnitPrice = unitPrice,
                    Quantity = reqItem.Quantity,
                    LineTotal = lineTotal,
                    Modifiers = selectedModifiers.Select(m => new CounterBillModifierDetailResponse
                    {
                        Name = m.Name,
                        Price = m.Price
                    }).ToList()
                });
            }

            // 6. Calculate Taxes & Service Charges
            decimal taxRate = settings?.TaxEnabled == true ? settings.TaxRate : 0.00m;
            decimal tax = Math.Round(subtotal * (taxRate / 100.00m), 2, MidpointRounding.AwayFromZero);

            decimal serviceChargeRate = settings?.ServiceChargeEnabled == true ? settings.ServiceChargeRate : 0.00m;
            decimal serviceCharge = Math.Round(subtotal * (serviceChargeRate / 100.00m), 2, MidpointRounding.AwayFromZero);

            decimal total = Math.Round(subtotal + tax + serviceCharge, 2, MidpointRounding.AwayFromZero);

            if (!request.DeferPayment && request.AmountTendered < total)
            {
                throw new DomainException($"Insufficient cash tendered. Total is {currency} {total:F2}, but received {currency} {request.AmountTendered:F2}.");
            }

            decimal changeGiven = request.DeferPayment ? 0 : Math.Round(request.AmountTendered - total, 2, MidpointRounding.AwayFromZero);

            // 7. Atomic Transaction: Concurrency Lock, Stock Validation & Order Creation
            var paidAtUtc = DateTime.UtcNow;
            string orderNumber;
            var publicToken = Guid.NewGuid().ToString("N");
            var distinctStockTrackedIds = menuItems.Where(m => m.StockTrackingEnabled).Select(m => m.Id).ToList();

            var efContext = _context as DbContext;
            using var txn = efContext != null ? await efContext.Database.BeginTransactionAsync(cancellationToken) : null;
            try
            {
                // Serialize counter bill creation per restaurant, including simultaneous retries.
                if (efContext != null && efContext.Database.IsRelational())
                {
                    await efContext.Database.ExecuteSqlInterpolatedAsync($"UPDATE restaurants SET \"Name\" = \"Name\" WHERE \"Id\" = {tenantId}", cancellationToken);
                    var retryOrder = await _context.Orders.AsNoTracking()
                        .Include(o => o.Items).Include(o => o.Payments).Include(o => o.Restaurant).Include(o => o.Cashier)
                        .FirstOrDefaultAsync(o => o.RestaurantId == tenantId && o.IdempotencyToken == request.IdempotencyKey, cancellationToken);
                    if (retryOrder != null)
                    {
                        if (retryOrder.IdempotencyPayloadHash != payloadHash)
                            throw new DomainException("Idempotency key has already been used for an order with different details.");
                        await txn!.CommitAsync(cancellationToken);
                        return MapToBillResponse(retryOrder);
                    }
                }
                // Lock stock-tracked items to prevent concurrent overselling
                if (efContext != null && efContext.Database.IsRelational())
                {
                    foreach (var stockItemId in distinctStockTrackedIds.OrderBy(id => id))
                    {
                        await efContext.Database.ExecuteSqlRawAsync(
                            "UPDATE menu_items SET \"StockQuantity\" = \"StockQuantity\" WHERE \"Id\" = {0}",
                            stockItemId);
                    }

                    // Reload stock-tracked items from database after acquiring row locks
                    // so we evaluate availability against fresh committed stock counts
                    foreach (var menuItem in menuItems.Where(m => m.StockTrackingEnabled))
                    {
                        await efContext.Entry(menuItem).ReloadAsync(cancellationToken);
                    }
                }

                // Check active online reservations inside transaction
                var activeReservationsMap = new Dictionary<Guid, int>();
                if (distinctStockTrackedIds.Any())
                {
                    activeReservationsMap = await _context.StockReservations
                        .Where(r => distinctStockTrackedIds.Contains(r.MenuItemId) && r.ExpiresAtUtc > DateTime.UtcNow)
                        .GroupBy(r => r.MenuItemId)
                        .Select(g => new { MenuItemId = g.Key, Quantity = g.Sum(r => r.Quantity) })
                        .ToDictionaryAsync(r => r.MenuItemId, r => r.Quantity, cancellationToken);
                }

                // Validate and decrement stock
                foreach (var menuItem in menuItems.Where(m => m.StockTrackingEnabled))
                {
                    int requestedQty = request.Items.Where(i => i.MenuItemId == menuItem.Id).Sum(i => i.Quantity);
                    int activeOnlineReservations = activeReservationsMap.GetValueOrDefault(menuItem.Id, 0);
                    int currentStock = menuItem.StockQuantity ?? 0;
                    int availableStock = currentStock - activeOnlineReservations;

                    if (availableStock < requestedQty)
                    {
                        throw new DomainException($"Not enough stock for '{menuItem.Name}'. Only {availableStock} available for counter purchase.");
                    }

                    // Decrement stock permanently
                    menuItem.StockQuantity = currentStock - requestedQty;
                }

                // Sequential order number ORD-XXXX
                var orderCount = await _context.Orders
                    .IgnoreQueryFilters()
                    .CountAsync(o => o.RestaurantId == tenantId, cancellationToken);
                orderNumber = $"ORD-{1001 + orderCount}";

                var order = new Order
                {
                    OrderNumber = orderNumber,
                    PublicOrderToken = publicToken,
                    Status = request.DeferPayment ? OrderStatus.PendingPayment : OrderStatus.Paid,
                    PaymentStatus = request.DeferPayment ? PaymentStatus.Pending : PaymentStatus.Paid,
                    Channel = OrderChannel.Counter,
                    FulfillmentType = request.FulfillmentType ?? FulfillmentType.Pickup,
                    Subtotal = subtotal,
                    Discount = 0.00m,
                    Tax = tax,
                    ServiceCharge = serviceCharge,
                    Total = total,
                    RestaurantId = tenantId,
                    CashierId = cashierId,
                    CustomerName = string.IsNullOrWhiteSpace(request.CustomerName) ? null : request.CustomerName.Trim(),
                    CustomerPhone = string.IsNullOrWhiteSpace(request.CustomerPhone) ? null : request.CustomerPhone.Trim(),
                    IdempotencyToken = request.IdempotencyKey,
                    IdempotencyPayloadHash = payloadHash,
                    BillProcessed = true,
                    BillProcessedAtUtc = paidAtUtc,
                    Items = orderItems
                };

                await _context.Orders.AddAsync(order, cancellationToken);

                var payment = new Payment
                {
                    OrderId = order.Id,
                    RestaurantId = tenantId,
                    TransactionId = $"CASH-{orderNumber}",
                    Gateway = "Cash",
                    Amount = total,
                    AmountTendered = request.AmountTendered,
                    ChangeGiven = changeGiven,
                    Currency = currency,
                    Status = PaymentStatus.Paid,
                    CashierId = cashierId,
                    PaidAtUtc = paidAtUtc
                };

                if (!request.DeferPayment) await _context.Payments.AddAsync(payment, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);
                if (txn != null)
                {
                    await txn.CommitAsync(cancellationToken);
                }

                // Broadcast stock availability updates
                foreach (var stockItemId in distinctStockTrackedIds)
                {
                    var updatedItem = menuItems.First(m => m.Id == stockItemId);
                    int remainingOnlineReservations = activeReservationsMap.GetValueOrDefault(stockItemId, 0);
                    int available = (updatedItem.StockQuantity ?? 0) - remainingOnlineReservations;
                    await _inventoryNotifier.NotifyAvailabilityChangedAsync(tenantId, stockItemId, available, Array.Empty<PendingReservation>());
                }

                return new CounterBillResponse
                {
                    PaymentStatus = order.PaymentStatus.ToString(),
                    CreatedAtUtc = order.CreatedUtc,
                    Payments = request.DeferPayment ? new() : new() { new CounterPaymentDetail { Method = "Cash", Amount = total } },
                    OrderId = order.Id,
                    FulfillmentType = order.FulfillmentType.ToString(),
                    OrderNumber = order.OrderNumber,
                    PublicOrderToken = order.PublicOrderToken,
                    RestaurantId = tenantId,
                    RestaurantName = restaurant.Name,
                    RestaurantAddress = restaurant.Address,
                    RestaurantPhone = restaurant.Phone,
                    RestaurantLogoUrl = restaurant.Logo,
                    Currency = currency,
                    Subtotal = subtotal,
                    Tax = tax,
                    ServiceCharge = serviceCharge,
                    Total = total,
                    AmountTendered = request.DeferPayment ? 0 : request.AmountTendered,
                    ChangeGiven = changeGiven,
                    PaymentMethod = request.DeferPayment ? "Unpaid" : "Cash",
                    CashierName = cashierName,
                    PaidAtUtc = paidAtUtc,
                    CustomerName = order.CustomerName,
                    CustomerPhone = order.CustomerPhone,
                    Items = itemDetailResponses
                };
            }
            catch
            {
                if (txn != null)
                {
                    await txn.RollbackAsync(cancellationToken);
                }
                throw;
            }
        }

        public async Task<List<CounterBillResponse>> GetUnpaidBillsAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var orders = await _context.Orders.AsNoTracking()
                .Include(o => o.Items).Include(o => o.Payments).Include(o => o.Restaurant).Include(o => o.Cashier)
                .Where(o => o.RestaurantId == tenantId && o.Channel == OrderChannel.Counter && o.Status == OrderStatus.PendingPayment)
                .OrderByDescending(o => o.CreatedUtc).ToListAsync(cancellationToken);
            return orders.Select(MapToBillResponse).ToList();
        }

        public async Task<CounterBillResponse> CollectPaymentAsync(Guid orderId, CollectCounterPaymentRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            if (request?.Payments == null || request.Payments.Count == 0 || request.Payments.Count > 3)
                throw new DomainException("Enter cash, card or UPI payment amounts.");
            if (request.Payments.Any(p => p.Method is not ("Cash" or "Card" or "UPI") || p.Amount <= 0 || decimal.Round(p.Amount, 2) != p.Amount)
                || request.Payments.Select(p => p.Method).Distinct().Count() != request.Payments.Count)
                throw new DomainException("Payment methods must be unique Cash, Card or UPI with positive amounts of at most two decimal places.");
            var cash = request.Payments.Where(p => p.Method == "Cash").Sum(p => p.Amount);
            if (request.CashTendered < cash || request.CashTendered < 0 || decimal.Round(request.CashTendered, 2) != request.CashTendered || (cash == 0 && request.CashTendered != 0))
                throw new DomainException("Cash received must cover the cash payment. Only cash can have change.");

            var db = _context as DbContext;
            using var txn = db != null ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
            if (db != null && db.Database.IsRelational())
                await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE orders SET \"LastModifiedUtc\" = \"LastModifiedUtc\" WHERE \"Id\" = {orderId} AND \"RestaurantId\" = {tenantId}", cancellationToken);
            var order = await _context.Orders.Include(o => o.Items).Include(o => o.Payments).Include(o => o.Restaurant).Include(o => o.Cashier)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.RestaurantId == tenantId, cancellationToken)
                ?? throw new KeyNotFoundException("Bill not found.");
            if (db != null && db.Database.IsRelational()) await db.Entry(order).ReloadAsync(cancellationToken);
            if (order.Channel != OrderChannel.Counter) throw new DomainException("Only counter bills can be paid here.");
            if (order.PaymentStatus == PaymentStatus.Paid)
            {
                var paid = order.Payments.Where(p => p.Status == PaymentStatus.Paid).ToList();
                if (paid.Count != request.Payments.Count || request.Payments.Any(p => !paid.Any(x => x.Gateway == p.Method && x.Amount == p.Amount))
                    || paid.Where(p => p.Gateway == "Cash").Sum(p => p.AmountTendered ?? p.Amount) != request.CashTendered)
                    throw new DomainException("This bill is already paid with different payment details.");
                return MapToBillResponse(order);
            }
            if (order.Status != OrderStatus.PendingPayment) throw new DomainException("Only unpaid bills can be marked paid.");
            if (request.Payments.Sum(p => p.Amount) != order.Total) throw new DomainException("Payment amounts must exactly match the bill total.");
            var currency = await _context.RestaurantSettings.Where(s => s.RestaurantId == tenantId).Select(s => s.Currency).FirstOrDefaultAsync(cancellationToken) ?? "INR";
            foreach (var part in request.Payments)
            {
                var payment = new Payment
                {
                    OrderId = order.Id, RestaurantId = tenantId, TransactionId = $"COUNTER-{order.Id:N}-{part.Method}",
                    Gateway = part.Method, Amount = part.Amount, Currency = currency, Status = PaymentStatus.Paid,
                    AmountTendered = part.Method == "Cash" ? request.CashTendered : part.Amount,
                    ChangeGiven = part.Method == "Cash" ? request.CashTendered - cash : 0,
                    CashierId = _currentUser.Id, PaidAtUtc = DateTime.UtcNow
                };
                await _context.Payments.AddAsync(payment, cancellationToken);
            }
            order.MarkPaid();
            await _context.SaveChangesAsync(cancellationToken);
            if (txn != null) await txn.CommitAsync(cancellationToken);
            return MapToBillResponse(order);
        }

        public async Task<CounterBillResponse> GetBillByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();

            var order = await _context.Orders
                .Include(o => o.Items)
                .Include(o => o.Payments)
                .Include(o => o.Restaurant)
                .Include(o => o.Cashier)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.RestaurantId == tenantId, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Bill not found.");
            }

            return MapToBillResponse(order);
        }

        public async Task<CounterBillResponse> GetBillByOrderNumberAsync(string orderNumber, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();

            var order = await _context.Orders
                .Include(o => o.Items)
                .Include(o => o.Payments)
                .Include(o => o.Restaurant)
                .Include(o => o.Cashier)
                .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber && o.RestaurantId == tenantId, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException($"Bill with number '{orderNumber}' not found.");
            }

            return MapToBillResponse(order);
        }

        private static string ComputePayloadHash(SubmitCounterBillRequest request)
        {
            var sb = new StringBuilder();
            var sortedItems = request.Items.OrderBy(i => i.MenuItemId).ToList();
            foreach (var item in sortedItems)
            {
                sb.Append($"{item.MenuItemId}:{item.Quantity}:[");
                if (item.ModifierIds != null)
                {
                    sb.Append(string.Join(",", item.ModifierIds.OrderBy(id => id)));
                }
                sb.Append("];");
            }
            sb.Append($"|Deferred:{request.DeferPayment}|Fulfillment:{request.FulfillmentType}");
            sb.Append($"|Tendered:{request.AmountTendered:F2}");
            sb.Append($"|Cust:{request.CustomerName?.Trim()}|Phone:{request.CustomerPhone?.Trim()}");

            using var sha = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            var hash = sha.ComputeHash(bytes);
            return Convert.ToHexString(hash);
        }

        private static CounterBillResponse MapToBillResponse(Order order)
        {
            var payment = order.Payments.FirstOrDefault(p => p.Status == PaymentStatus.Paid) 
                          ?? order.Payments.FirstOrDefault();

            var itemResponses = order.Items.Select(item =>
            {
                var modifiers = new List<CounterBillModifierDetailResponse>();
                if (!string.IsNullOrWhiteSpace(item.SelectedModifiersJson))
                {
                    try
                    {
                        var parsed = JsonSerializer.Deserialize<List<CounterBillModifierDetailResponse>>(
                            item.SelectedModifiersJson,
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        if (parsed != null) modifiers = parsed;
                    }
                    catch
                    {
                        // Ignore modifier deserialization error for backward compatibility
                    }
                }

                return new CounterBillItemDetailResponse
                {
                    MenuItemId = item.MenuItemId,
                    ItemName = item.ItemName,
                    UnitPrice = item.UnitPrice,
                    Quantity = item.Quantity,
                    LineTotal = item.LineTotal,
                    Modifiers = modifiers
                };
            }).ToList();

            return new CounterBillResponse
            {
                PaymentStatus = order.PaymentStatus.ToString(),
                CreatedAtUtc = order.CreatedUtc,
                Payments = order.Payments.Where(p => p.Status == PaymentStatus.Paid).Select(p => new CounterPaymentDetail { Method = p.Gateway, Amount = p.Amount }).ToList(),
                OrderId = order.Id,
                FulfillmentType = order.FulfillmentType.ToString(),
                OrderNumber = order.OrderNumber,
                PublicOrderToken = order.PublicOrderToken,
                RestaurantId = order.RestaurantId,
                RestaurantName = order.Restaurant?.Name ?? "Restaurant",
                RestaurantAddress = order.Restaurant?.Address,
                RestaurantPhone = order.Restaurant?.Phone,
                RestaurantLogoUrl = order.Restaurant?.Logo,
                Currency = payment?.Currency ?? "INR",
                Subtotal = order.Subtotal,
                Tax = order.Tax,
                ServiceCharge = order.ServiceCharge,
                Total = order.Total,
                AmountTendered = order.Payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.AmountTendered ?? p.Amount),
                ChangeGiven = order.Payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.ChangeGiven ?? 0),
                PaymentMethod = order.PaymentStatus != PaymentStatus.Paid ? "Unpaid" : order.Payments.Count(p => p.Status == PaymentStatus.Paid) > 1 ? "Mixed" : payment?.Gateway ?? "Cash",
                CashierName = order.Cashier?.Username ?? "Staff",
                PaidAtUtc = payment?.PaidAtUtc ?? order.CreatedUtc,
                CustomerName = order.CustomerName,
                CustomerPhone = order.CustomerPhone,
                Items = itemResponses
            };
        }
    }
}
