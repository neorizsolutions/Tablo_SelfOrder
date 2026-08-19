using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablu.Application.Common.Interfaces;
using Tablu.Application.Orders;
using Tablu.Domain.Entities;
using Tablu.Domain.Enums;
using Tablu.Domain.Exceptions;

namespace Tablu.Application.Services
{
    public class OrderService : IOrderService
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentTenant _currentTenant;

        public OrderService(IApplicationDbContext context, ICurrentTenant currentTenant)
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

        private async Task<Order> CreateOrderInternalAsync(
            Guid tenantId,
            Guid tableId,
            IEnumerable<CreateOrderItemRequest> items,
            CancellationToken cancellationToken)
        {
            // 1. Validate Table
            var table = await _context.RestaurantTables
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tableId && t.RestaurantId == tenantId, cancellationToken);

            if (table == null)
            {
                throw new DomainException("Invalid table selection. The table must belong to the same restaurant.");
            }

            if (!table.IsActive)
            {
                throw new DomainException("The selected table is inactive.");
            }

            // 2. Normalize and check empty order
            if (items == null || !items.Any())
            {
                throw new DomainException("Order must contain at least one item.");
            }

            var normalizedItems = items
                .GroupBy(i => i.MenuItemId)
                .Select(g => new { MenuItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
                .ToList();

            // 3. Validate Menu Items and load prices/names authoritatively
            var menuItemIds = normalizedItems.Select(ni => ni.MenuItemId).ToList();
            var menuItems = await _context.MenuItems
                .Include(mi => mi.Category)
                .IgnoreQueryFilters()
                .Where(mi => menuItemIds.Contains(mi.Id) && mi.RestaurantId == tenantId)
                .ToListAsync(cancellationToken);

            // Reject order if any requested item does not exist in this tenant's menu
            if (menuItems.Count < normalizedItems.Count)
            {
                throw new DomainException("One or more selected menu items are invalid or belong to a different restaurant.");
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
            }

            // 4. Fetch Restaurant settings for taxes & charges
            var settings = await _context.RestaurantSettings
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.RestaurantId == tenantId, cancellationToken);

            decimal subtotal = 0.00m;
            var orderItems = new List<OrderItem>();

            foreach (var normalizedItem in normalizedItems)
            {
                var menuItem = menuItems.First(mi => mi.Id == normalizedItem.MenuItemId);
                decimal unitPriceSnapshot = menuItem.Price;
                decimal lineTotal = unitPriceSnapshot * normalizedItem.Quantity;

                subtotal += lineTotal;

                orderItems.Add(new OrderItem
                {
                    MenuItemId = menuItem.Id,
                    ItemName = menuItem.Name,
                    UnitPrice = unitPriceSnapshot,
                    Quantity = normalizedItem.Quantity,
                    LineTotal = lineTotal,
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
                Status = OrderStatus.Placed,
                Subtotal = subtotal,
                Discount = 0.00m,
                Tax = tax,
                ServiceCharge = serviceCharge,
                Total = total,
                RestaurantId = tenantId,
                RestaurantTableId = tableId,
                Items = orderItems
            };

            await _context.Orders.AddAsync(order, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return order;
        }

        public async Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var order = await CreateOrderInternalAsync(tenantId, request.TableId, request.Items, cancellationToken);
            return MapToResponse(order);
        }

        public async Task<PublicOrderResponse> CreatePublicOrderAsync(CreatePublicOrderRequest request, CancellationToken cancellationToken = default)
        {
            // Resolve QR context anonymously (ignore query filters because there's no staff claims token)
            var table = await _context.RestaurantTables
                .Include(t => t.Restaurant)
                .ThenInclude(r => r.Settings)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.QrToken == request.QrToken, cancellationToken);

            if (table == null)
            {
                throw new KeyNotFoundException("Invalid or expired QR code.");
            }

            if (!table.IsActive)
            {
                throw new DomainException("This table is currently unavailable for ordering.");
            }

            if (table.Restaurant.Settings == null || !table.Restaurant.Settings.OrderingEnabled)
            {
                throw new DomainException("Online ordering is currently unavailable.");
            }

            var order = await CreateOrderInternalAsync(table.RestaurantId, table.Id, request.Items, cancellationToken);

            return MapPublicResponse(order, table.Restaurant.Name, table.TableNumber);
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

            return MapPublicResponse(order, order.Restaurant.Name, order.Table.TableNumber);
        }

        private PublicOrderResponse MapPublicResponse(Order order, string restaurantName, string tableNumber)
        {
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
                order.PublicOrderToken
            );
        }

        public async Task<IEnumerable<OrderResponse>> GetOrdersAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var orders = await _context.Orders
                .Include(o => o.Items)
                .Where(o => o.RestaurantId == tenantId)
                .OrderByDescending(o => o.CreatedUtc)
                .ToListAsync(cancellationToken);

            return orders.Select(MapToResponse);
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

        public async Task<OrderResponse> AcceptOrderAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id && o.RestaurantId == tenantId, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            order.Accept();
            await _context.SaveChangesAsync(cancellationToken);

            return MapToResponse(order);
        }

        public async Task<OrderResponse> PrepareOrderAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id && o.RestaurantId == tenantId, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            order.StartPreparing();
            await _context.SaveChangesAsync(cancellationToken);

            return MapToResponse(order);
        }

        public async Task<OrderResponse> ReadyOrderAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id && o.RestaurantId == tenantId, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            order.MarkReady();
            await _context.SaveChangesAsync(cancellationToken);

            return MapToResponse(order);
        }

        public async Task<OrderResponse> ServeOrderAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id && o.RestaurantId == tenantId, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            order.Serve();
            await _context.SaveChangesAsync(cancellationToken);

            return MapToResponse(order);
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

            order.Cancel();
            await _context.SaveChangesAsync(cancellationToken);

            return MapToResponse(order);
        }

        private OrderResponse MapToResponse(Order order)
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
                order.Items.Select(i => new OrderItemResponse(i.Id, i.MenuItemId, i.ItemName, i.UnitPrice, i.Quantity, i.LineTotal)),
                order.CreatedUtc,
                order.PublicOrderToken
            );
        }
    }
}
