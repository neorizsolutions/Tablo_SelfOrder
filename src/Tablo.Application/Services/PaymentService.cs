using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Payments;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;

namespace Tablo.Application.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentTenant _currentTenant;
        private readonly IPaymentProviderFactory _providerFactory;
        private readonly IInventoryNotifier _inventoryNotifier;
        private readonly IRestaurantEntitlementService? _entitlementService;

        public PaymentService(
            IApplicationDbContext context, 
            ICurrentTenant currentTenant,
            IPaymentProviderFactory providerFactory,
            IInventoryNotifier inventoryNotifier,
            IRestaurantEntitlementService? entitlementService = null)
        {
            _context = context;
            _currentTenant = currentTenant;
            _providerFactory = providerFactory;
            _inventoryNotifier = inventoryNotifier;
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

        public async Task<PaymentIntentResponse> CreatePaymentIntentAsync(Guid orderId, string gatewayName, CancellationToken cancellationToken = default)
        {
            var order = await _context.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            if (order.Channel == OrderChannel.Counter) throw new DomainException("Counter bills must be paid through counter billing.");

            if (_entitlementService != null)
            {
                var hasOrdering = await _entitlementService.HasModuleAsync(order.RestaurantId, Tablo.Domain.Common.AppModules.OnlineOrdering, cancellationToken);
                if (!hasOrdering)
                {
                    throw new DomainException("Online ordering is not enabled for this restaurant.");
                }
            }

            if (order.PaymentStatus == PaymentStatus.Paid)
            {
                throw new DomainException("Order is already paid.");
            }

            var settings = await _context.RestaurantSettings
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.RestaurantId == order.RestaurantId, cancellationToken);
            
            if (settings == null)
            {
                throw new DomainException("Restaurant settings not found.");
            }

            var provider = _providerFactory.GetProvider(gatewayName);
            var response = await provider.CreatePaymentIntentAsync(order, settings, cancellationToken);

            // Scoped payment reuse: verify if this underlying transaction ID has already been recorded for this tenant
            var existingPayment = await _context.Payments
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.RestaurantId == order.RestaurantId && p.TransactionId == response.TransactionId, cancellationToken);

            if (existingPayment != null)
            {
                if (existingPayment.OrderId != order.Id)
                {
                    throw new DomainException("Payment transaction is already associated with another order.");
                }

                // Payment intent already recorded for this order and tenant
                return response;
            }

            try
            {
                // Record the pending payment
                var payment = new Payment
                {
                    OrderId = order.Id,
                    TransactionId = response.TransactionId,
                    Gateway = provider.GatewayName,
                    Amount = order.Total,
                    Currency = settings.Currency,
                    Status = PaymentStatus.Pending,
                    RestaurantId = order.RestaurantId
                };

                await _context.Payments.AddAsync(payment, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Concurrent retry: if another thread recorded this payment intent for the same order and tenant, return cleanly
                var concurrentPayment = await _context.Payments
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(p => p.RestaurantId == order.RestaurantId && p.TransactionId == response.TransactionId, cancellationToken);

                if (concurrentPayment != null && concurrentPayment.OrderId == order.Id)
                {
                    return response;
                }

                throw;
            }

            return response;
        }

        public async Task ProcessWebhookAsync(
            string gateway,
            string rawPayload,
            IDictionary<string, string> headers,
            CancellationToken cancellationToken = default)
        {
            var provider = _providerFactory.GetProvider(gateway);

            // Webhook parsing
            var webhookEvent = await provider.ParseWebhookEventAsync(rawPayload);

            if (string.IsNullOrWhiteSpace(webhookEvent.TransactionId) || webhookEvent.Status == "Ignored")
            {
                return; // Nothing to do
            }

            // Fetch payment (Ignore global tenant filter since webhooks are anonymous calls)
            var payment = await _context.Payments
                .Include(p => p.Order)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.TransactionId == webhookEvent.TransactionId || p.OrderId.ToString() == webhookEvent.TransactionId, cancellationToken);

            if (payment == null)
            {
                throw new KeyNotFoundException($"Payment transaction or order '{webhookEvent.TransactionId}' not found.");
            }

            if (payment.Status != PaymentStatus.Pending)
            {
                // Already processed, exit to prevent duplicate handler updates (Idempotency)
                return;
            }

            // Fetch tenant settings to obtain verification secret
            var settings = await _context.RestaurantSettings
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.RestaurantId == payment.RestaurantId, cancellationToken);

            // Crypographic Signature Verification
            if (settings != null && !string.IsNullOrWhiteSpace(settings.PaymentWebhookSecret))
            {
                var isValid = await provider.ValidateWebhookSignatureAsync(rawPayload, headers, settings.PaymentWebhookSecret);
                if (!isValid)
                {
                    throw new DomainException("Cryptographic webhook signature mismatch.");
                }
            }

            if (_context is not DbContext efContext)
            {
                throw new InvalidOperationException("DbContext is required for transactions.");
            }

            var strategy = efContext.Database.CreateExecutionStrategy();
            const int maxRetries = 5;
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    await strategy.ExecuteAsync(async () =>
                    {
                        efContext.ChangeTracker.Clear();
                        var isRelational = efContext.Database.IsRelational();
                        using var txn = isRelational ? await efContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken) : null;

                        var dbPayment = await _context.Payments
                            .Include(p => p.Order)
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(p => p.Id == payment.Id, cancellationToken);

                        if (dbPayment == null || dbPayment.Order == null)
                        {
                            throw new KeyNotFoundException("Payment or associated Order not found.");
                        }

                        if (dbPayment.Status == PaymentStatus.Paid || dbPayment.Order.PaymentStatus == PaymentStatus.Paid)
                        {
                            // Already processed and confirmed paid (prevents duplicate execution on concurrent verify/webhook)
                            return;
                        }

                        dbPayment.Status = webhookEvent.IsSuccess ? PaymentStatus.Paid : PaymentStatus.Failed;
                        dbPayment.RawWebhookData = rawPayload.Length > 4000 ? rawPayload.Substring(0, 4000) : rawPayload;

                        if (webhookEvent.IsSuccess)
                        {
                            var reservations = await _context.StockReservations
                                .IgnoreQueryFilters()
                                .Where(r => r.OrderId == dbPayment.OrderId)
                                .ToListAsync(cancellationToken);

                            if (reservations.Any())
                            {
                                var distinctMenuItemIds = reservations.Select(r => r.MenuItemId).Distinct().ToList();
                                if (isRelational)
                                {
                                    foreach (var menuItemId in distinctMenuItemIds.OrderBy(id => id))
                                    {
                                        await efContext.Database.ExecuteSqlRawAsync(
                                            "UPDATE menu_items SET \"StockQuantity\" = \"StockQuantity\" WHERE \"Id\" = {0}",
                                            menuItemId);
                                    }
                                }
                            }

                            if (reservations.Any(r => r.ExpiresAtUtc <= DateTime.UtcNow))
                            {
                                dbPayment.Order.MarkPaymentFailed();
                                dbPayment.FailureReason = "Reservation expired before payment completed. Requires refund.";
                                dbPayment.Status = PaymentStatus.Failed;
                            }
                            else
                            {
                                dbPayment.Order.MarkPaid();
                                dbPayment.Status = PaymentStatus.Paid;

                                if (reservations.Any())
                                {
                                    var menuItems = await _context.MenuItems
                                        .IgnoreQueryFilters()
                                        .Where(m => reservations.Select(r => r.MenuItemId).Contains(m.Id))
                                        .ToListAsync(cancellationToken);

                                    foreach (var reservation in reservations)
                                    {
                                        var menuItem = menuItems.FirstOrDefault(m => m.Id == reservation.MenuItemId);
                                        if (menuItem != null && menuItem.StockTrackingEnabled && menuItem.StockQuantity.HasValue)
                                        {
                                            menuItem.StockQuantity -= reservation.Quantity;
                                        }
                                    }

                                    _context.StockReservations.RemoveRange(reservations);
                                }
                            }
                        }
                        else
                        {
                            dbPayment.Order.MarkPaymentFailed();
                            dbPayment.FailureReason = webhookEvent.ErrorMessage ?? "Gateway reported transaction failure.";
                            dbPayment.Status = PaymentStatus.Failed;
                        }

                        dbPayment.LastModifiedUtc = DateTime.UtcNow;
                        dbPayment.Order.LastModifiedUtc = DateTime.UtcNow;

                        await _context.SaveChangesAsync(cancellationToken);
                        if (txn != null) await txn.CommitAsync(cancellationToken);

                        payment.Status = dbPayment.Status;
                    });
                    break;
                }
                catch (Exception ex) when (IsSerializationFailure(ex) && attempt < maxRetries)
                {
                    await Task.Delay(25 * attempt, cancellationToken);
                }
            }

            // SignalR broadcast of authoritative availability for stock-tracked items consumed by this payment
            if (webhookEvent.IsSuccess && payment.Status == PaymentStatus.Paid)
            {
                var orderItems = await _context.OrderItems
                    .IgnoreQueryFilters()
                    .Where(i => i.OrderId == payment.OrderId)
                    .ToListAsync(cancellationToken);

                var distinctMenuItemIds = orderItems.Select(i => i.MenuItemId).Distinct().ToList();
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
                    await _inventoryNotifier.NotifyAvailabilityChangedAsync(payment.RestaurantId, menuItem.Id, availableStock, activeReservationsQuery);
                }
            }
        }

        public async Task<VerifyPaymentResponse> VerifyPaymentAsync(VerifyPaymentRequest request, CancellationToken cancellationToken = default)
        {
            // Public endpoint — use IgnoreQueryFilters so orders are accessible without tenant session.
            // Note: we avoid Include() together with IgnoreQueryFilters() due to EF InMemory behavior;
            // we load related data via separate queries instead.
            var order = await _context.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            // IDEMPOTENCY: if already paid, load payment separately and return success
            if (order.PaymentStatus == PaymentStatus.Paid)
            {
                var existingPayment = await _context.Payments
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(p => p.OrderId == request.OrderId && p.Status == PaymentStatus.Paid, cancellationToken);

                var restaurantName = (await _context.Restaurants
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(r => r.Id == order.RestaurantId, cancellationToken))?.Name;

                return new VerifyPaymentResponse(
                    order.Id,
                    order.OrderNumber,
                    order.PublicOrderToken,
                    order.Total,
                    existingPayment?.Currency ?? "INR",
                    existingPayment?.TransactionId ?? request.RazorpayPaymentId,
                    IsVerified: true,
                    RestaurantName: restaurantName
                );
            }

            if (order.Status != Domain.Enums.OrderStatus.PendingPayment)
            {
                throw new DomainException($"Order cannot be verified in {order.Status} state. Only PendingPayment orders can be verified.");
            }

            // Load payment record matching the Razorpay Order ID (stored as TransactionId)
            var payment = await _context.Payments
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.TransactionId == request.RazorpayOrderId && p.OrderId == request.OrderId, cancellationToken);

            if (payment == null)
            {
                throw new KeyNotFoundException($"Payment record for Razorpay Order '{request.RazorpayOrderId}' not found.");
            }

            // Load restaurant settings to get the API secret (for signature verification)
            var settings = await _context.RestaurantSettings
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.RestaurantId == order.RestaurantId, cancellationToken);

            if (settings == null || string.IsNullOrWhiteSpace(settings.PaymentApiSecret))
            {
                throw new DomainException("Payment configuration is incomplete for this restaurant.");
            }

            // CRYPTOGRAPHIC SIGNATURE VERIFICATION
            // Razorpay: HMAC-SHA256("{razorpayOrderId}|{razorpayPaymentId}", apiSecret) must match signature
            var provider = _providerFactory.GetProvider("Razorpay");
            var isValid = await provider.VerifyPaymentSignatureAsync(
                request.RazorpayOrderId,
                request.RazorpayPaymentId,
                request.RazorpaySignature,
                settings.PaymentApiSecret);

            if (!isValid)
            {
                throw new DomainException("Payment signature verification failed. Payment could not be confirmed.");
            }

            if (_context is not DbContext efContext)
            {
                throw new InvalidOperationException("DbContext is required for transactions.");
            }

            var consumedMenuItemIds = new List<Guid>();

            var strategy = efContext.Database.CreateExecutionStrategy();
            const int maxRetries = 5;
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    await strategy.ExecuteAsync(async () =>
                    {
                        efContext.ChangeTracker.Clear();
                        var isRelational = efContext.Database.IsRelational();
                        using var txn = isRelational ? await efContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken) : null;

                        var dbOrder = await _context.Orders
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);

                        var dbPayment = await _context.Payments
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(p => p.TransactionId == request.RazorpayOrderId && p.OrderId == request.OrderId, cancellationToken);

                        if (dbOrder == null || dbPayment == null)
                        {
                            throw new KeyNotFoundException("Order or Payment record not found.");
                        }

                        if (dbPayment.Status == PaymentStatus.Paid || dbOrder.PaymentStatus == PaymentStatus.Paid)
                        {
                            // Already processed and confirmed paid (prevents duplicate execution on concurrent verify/webhook)
                            return;
                        }

                        // Handle inventory: check expiration, decrement stock, and remove reservations
                        var reservations = await _context.StockReservations
                            .IgnoreQueryFilters()
                            .Where(r => r.OrderId == dbOrder.Id)
                            .ToListAsync(cancellationToken);

                        if (reservations.Any())
                        {
                            var distinctMenuItemIds = reservations.Select(r => r.MenuItemId).Distinct().ToList();
                            if (isRelational)
                            {
                                foreach (var menuItemId in distinctMenuItemIds.OrderBy(id => id))
                                {
                                    await efContext.Database.ExecuteSqlRawAsync(
                                        "UPDATE menu_items SET \"StockQuantity\" = \"StockQuantity\" WHERE \"Id\" = {0}",
                                        menuItemId);
                                }
                            }
                        }

                        if (reservations.Any(r => r.ExpiresAtUtc <= DateTime.UtcNow))
                        {
                            dbOrder.MarkPaymentFailed();
                            dbPayment.Status = PaymentStatus.Failed;
                            dbPayment.FailureReason = "Reservation expired before payment completed. Requires refund.";
                            await _context.SaveChangesAsync(cancellationToken);
                            if (txn != null) await txn.CommitAsync(cancellationToken);

                            throw new DomainException("Payment arrived after reservation expiration. Payment cannot be accepted and requires a refund.");
                        }

                        // Mark order as Paid
                        dbOrder.MarkPaid();

                        if (reservations.Any())
                        {
                            consumedMenuItemIds = reservations.Select(r => r.MenuItemId).Distinct().ToList();
                            var menuItems = await _context.MenuItems
                                .IgnoreQueryFilters()
                                .Where(m => consumedMenuItemIds.Contains(m.Id))
                                .ToListAsync(cancellationToken);

                            foreach (var reservation in reservations)
                            {
                                var menuItem = menuItems.FirstOrDefault(m => m.Id == reservation.MenuItemId);
                                if (menuItem != null && menuItem.StockTrackingEnabled && menuItem.StockQuantity.HasValue)
                                {
                                    menuItem.StockQuantity -= reservation.Quantity;
                                }
                            }

                            _context.StockReservations.RemoveRange(reservations);
                        }

                        // Update payment record
                        dbPayment.Status = PaymentStatus.Paid;
                        dbPayment.LastModifiedUtc = DateTime.UtcNow;

                        await _context.SaveChangesAsync(cancellationToken);
                        if (txn != null) await txn.CommitAsync(cancellationToken);
                    });
                    break;
                }
                catch (Exception ex) when (IsSerializationFailure(ex) && attempt < maxRetries)
                {
                    await Task.Delay(25 * attempt, cancellationToken);
                }
            }

            // Broadcast real-time availability updates for the permanently consumed items
            if (consumedMenuItemIds.Any())
            {
                var menuItemsForBroadcast = await _context.MenuItems
                    .IgnoreQueryFilters()
                    .Where(m => consumedMenuItemIds.Contains(m.Id) && m.StockTrackingEnabled)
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
            }

            var finalRestaurantName = (await _context.Restaurants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.Id == order.RestaurantId, cancellationToken))?.Name;

            return new VerifyPaymentResponse(
                order.Id,
                order.OrderNumber,
                order.PublicOrderToken,
                order.Total,
                payment.Currency,
                request.RazorpayPaymentId,
                IsVerified: true,
                RestaurantName: finalRestaurantName
            );
        }

        private static bool IsSerializationFailure(Exception ex)
        {
            var cur = ex;
            while (cur != null)
            {
                if (cur.GetType().Name == "PostgresException")
                {
                    var sqlStateProp = cur.GetType().GetProperty("SqlState");
                    var sqlState = sqlStateProp?.GetValue(cur) as string;
                    if (sqlState == "40001") return true;
                }
                if (cur.Message.Contains("40001") || cur.Message.Contains("could not serialize access"))
                {
                    return true;
                }
                cur = cur.InnerException;
            }
            return false;
        }
    }
}
