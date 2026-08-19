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

        public async Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();

            // 1. Validate Table
            var table = await _context.RestaurantTables
                .FirstOrDefaultAsync(t => t.Id == request.TableId && t.RestaurantId == tenantId, cancellationToken);

            if (table == null)
            {
                throw new DomainException("Invalid table selection. The table must belong to the same restaurant.");
            }

            if (!table.IsActive)
            {
                throw new DomainException("The selected table is inactive.");
            }

            // 2. Normalize and check empty order
            if (request.Items == null || !request.Items.Any())
            {
                throw new DomainException("Order must contain at least one item.");
            }

            var normalizedItems = request.Items
                .GroupBy(i => i.MenuItemId)
                .Select(g => new { MenuItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
                .ToList();

            // 3. Validate Menu Items and load prices/names authoritatively
            var menuItemIds = normalizedItems.Select(ni => ni.MenuItemId).ToList();
            var menuItems = await _context.MenuItems
                .Include(mi => mi.Category)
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
                Status = OrderStatus.Placed,
                Subtotal = subtotal,
                Discount = 0.00m,
                Tax = tax,
                ServiceCharge = serviceCharge,
                Total = total,
                RestaurantId = tenantId,
                RestaurantTableId = request.TableId,
                Items = orderItems
            };

            await _context.Orders.AddAsync(order, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return MapToResponse(order);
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
                order.CreatedUtc
            );
        }
    }
}
