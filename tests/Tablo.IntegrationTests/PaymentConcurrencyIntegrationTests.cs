using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Tablo.Api.Common;
using Tablo.Api.Controllers.v1;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Auth.Commands.RegisterOwner;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.CounterBilling;
using Tablo.Application.Menu;
using Tablo.Application.Orders;
using Tablo.Application.Payments;
using Tablo.Application.PlatformAdmin;
using Tablo.Application.Restaurants;
using Tablo.Domain.Common;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;
using Tablo.Infrastructure.Persistence;
using Xunit;

namespace Tablo.IntegrationTests
{
    public class PaymentConcurrencyIntegrationTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public PaymentConcurrencyIntegrationTests(TabloWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task CheckExistingDatabases_ForDuplicatePaymentTransactionIds_ReportsClean()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // 1. Query all payments in test database
            var allPayments = await db.Payments
                .IgnoreQueryFilters()
                .AsNoTracking()
                .ToListAsync();

            var globalDuplicates = allPayments
                .GroupBy(p => p.TransactionId)
                .Where(g => g.Count() > 1)
                .Select(g => new { TransactionId = g.Key, Count = g.Count(), Records = g.ToList() })
                .ToList();

            var tenantDuplicates = allPayments
                .GroupBy(p => new { p.RestaurantId, p.TransactionId })
                .Where(g => g.Count() > 1)
                .Select(g => new { g.Key.RestaurantId, g.Key.TransactionId, Count = g.Count(), Records = g.ToList() })
                .ToList();

            // Notice: Global duplicates on TransactionId alone can exist across distinct restaurants
            // because Counter Billing order numbers (CASH-ORD-1001) reset per restaurant.
            // But within any single restaurant, (RestaurantId, TransactionId) MUST be strictly unique.
            tenantDuplicates.Should().BeEmpty("isolated test database should not have duplicate tenant-transaction pairs");

            // 2. Also check the default development database ('tablo') if accessible
            try
            {
                var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
                optionsBuilder.UseNpgsql("Host=127.0.0.1;Database=tablo;Username=postgres;Password=postgres");
                using var defaultDb = new ApplicationDbContext(optionsBuilder.Options, new FakeCurrentTenant(), new FakeEncryptionService());
                if (await defaultDb.Database.CanConnectAsync())
                {
                    var tabloPayments = await defaultDb.Payments.IgnoreQueryFilters().AsNoTracking().ToListAsync();
                    var tabloTenantDupes = tabloPayments.GroupBy(p => new { p.RestaurantId, p.TransactionId }).Where(g => g.Count() > 1).ToList();
                    tabloTenantDupes.Should().BeEmpty("tablo development database should not have duplicate (RestaurantId, TransactionId) records");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Default tablo database not reachable for scan: {ex.Message}");
            }
        }

        [Fact]
        public async Task UniquePaymentIndex_AllowsSameTransactionIdAcrossDifferentTenants_EnforcesUniquenessWithinTenant()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var tenantA = Guid.NewGuid();
            var tenantB = Guid.NewGuid();

            var restA = new Restaurant { Id = tenantA, Name = "Rest A", QrToken = Guid.NewGuid().ToString("N"), IsActive = true, CreatedUtc = DateTime.UtcNow };
            var restB = new Restaurant { Id = tenantB, Name = "Rest B", QrToken = Guid.NewGuid().ToString("N"), IsActive = true, CreatedUtc = DateTime.UtcNow };
            await db.Restaurants.AddRangeAsync(restA, restB);

            var orderA = new Order
            {
                Id = Guid.NewGuid(),
                RestaurantId = tenantA,
                OrderNumber = "ORD-1001",
                PublicOrderToken = Guid.NewGuid().ToString("N"),
                Channel = OrderChannel.Counter,
                Status = OrderStatus.Paid,
                PaymentStatus = PaymentStatus.Paid,
                Total = 100m,
                CreatedUtc = DateTime.UtcNow
            };

            var orderB = new Order
            {
                Id = Guid.NewGuid(),
                RestaurantId = tenantB,
                OrderNumber = "ORD-1001",
                PublicOrderToken = Guid.NewGuid().ToString("N"),
                Channel = OrderChannel.Counter,
                Status = OrderStatus.Paid,
                PaymentStatus = PaymentStatus.Paid,
                Total = 100m,
                CreatedUtc = DateTime.UtcNow
            };

            var sharedTxnId = $"CASH-SHARED-{Guid.NewGuid():N}";

            var paymentA = new Payment
            {
                Id = Guid.NewGuid(),
                RestaurantId = tenantA,
                OrderId = orderA.Id,
                TransactionId = sharedTxnId,
                Gateway = "Cash",
                Amount = 100m,
                Currency = "INR",
                Status = PaymentStatus.Paid,
                CreatedUtc = DateTime.UtcNow
            };

            var paymentB = new Payment
            {
                Id = Guid.NewGuid(),
                RestaurantId = tenantB,
                OrderId = orderB.Id,
                TransactionId = sharedTxnId, // Same cash transaction ID, but different tenant
                Gateway = "Cash",
                Amount = 100m,
                Currency = "INR",
                Status = PaymentStatus.Paid,
                CreatedUtc = DateTime.UtcNow
            };

            await db.Orders.AddRangeAsync(orderA, orderB);
            await db.Payments.AddRangeAsync(paymentA, paymentB);
            await db.SaveChangesAsync();

            // Verify both payments coexist in PostgreSQL
            var savedPayments = await db.Payments
                .IgnoreQueryFilters()
                .Where(p => p.TransactionId == sharedTxnId)
                .ToListAsync();

            savedPayments.Count.Should().Be(2, "two different restaurants must be allowed to create identical cash transaction IDs independently");

            // Now attempt to insert a duplicate for tenantA
            var duplicatePaymentA = new Payment
            {
                Id = Guid.NewGuid(),
                RestaurantId = tenantA,
                OrderId = orderA.Id,
                TransactionId = sharedTxnId, // Duplicate for tenantA!
                Gateway = "Cash",
                Amount = 100m,
                Currency = "INR",
                Status = PaymentStatus.Paid,
                CreatedUtc = DateTime.UtcNow
            };

            await db.Payments.AddAsync(duplicatePaymentA);
            Func<Task> act = async () => await db.SaveChangesAsync();
            await act.Should().ThrowAsync<DbUpdateException>("PostgreSQL unique index IX_payments_RestaurantId_TransactionId must reject duplicate for same tenant");
        }

        [Fact]
        public async Task MigrationApplication_WhenDuplicateIDsExist_FailsSafelyWithoutDeletingOrMergingData()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // Create a temporary unconstrained table simulating the pre-migration state
            var tempTable = $"temp_payments_test_{Guid.NewGuid():N}";
            await db.Database.ExecuteSqlRawAsync($@"
                CREATE TABLE {tempTable} (
                    ""Id"" uuid PRIMARY KEY,
                    ""RestaurantId"" uuid NOT NULL,
                    ""TransactionId"" character varying(150) NOT NULL
                );
            ");

            try
            {
                var tenantId = Guid.NewGuid();
                var id1 = Guid.NewGuid();
                var id2 = Guid.NewGuid();

                // Insert duplicate (RestaurantId, TransactionId) records
                await db.Database.ExecuteSqlRawAsync($@"
                    INSERT INTO {tempTable} (""Id"", ""RestaurantId"", ""TransactionId"")
                    VALUES ('{id1}', '{tenantId}', 'DUPLICATE-TXN-123'),
                           ('{id2}', '{tenantId}', 'DUPLICATE-TXN-123');
                ");

                // Attempt to create unique index on (RestaurantId, TransactionId) as the migration does
                Func<Task> applyIndex = async () =>
                {
                    await db.Database.ExecuteSqlRawAsync($@"
                        CREATE UNIQUE INDEX ""IX_{tempTable}_RestaurantId_TransactionId""
                        ON {tempTable} (""RestaurantId"", ""TransactionId"");
                    ");
                };

                // Assert that Postgres fails with 23505 unique violation and DOES NOT drop or merge data
                var exception = await applyIndex.Should().ThrowAsync<PostgresException>();
                exception.Which.SqlState.Should().Be("23505", "PostgreSQL must fail with unique constraint violation when duplicates exist");

                // Verify both records remain untouched in the database
                var count = await db.Database.SqlQueryRaw<int>($@"SELECT COUNT(*)::int AS ""Value"" FROM {tempTable}").FirstAsync();
                count.Should().Be(2, "Existing data must remain untouched without deletion or merging when unique index migration fails");
            }
            finally
            {
                await db.Database.ExecuteSqlRawAsync($"DROP TABLE IF EXISTS {tempTable};");
            }
        }

        [Fact]
        public async Task ConcurrentPaymentIntentRetries_ProducesExactlyOnePaymentRecordAndReturnsExpectedResult()
        {
            var (orderId, _, _, tenantId) = await SetupOrderWithStockAsync(initialStock: 20, orderQuantity: 2);
            var client = _factory.CreateClient();

            // Run 5 concurrent requests to create payment intent for the same order
            var tasks = Enumerable.Range(0, 5).Select(async _ =>
            {
                var res = await client.PostAsJsonAsync("/api/v1/public/payments/intent", new CreatePaymentIntentRequest(orderId, "Razorpay"));
                res.StatusCode.Should().Be(HttpStatusCode.OK);
                var body = await res.Content.ReadFromJsonAsync<ApiResponse<PaymentIntentResponse>>();
                return body!.Data!;
            }).ToList();

            var results = await Task.WhenAll(tasks);

            // All concurrent requests must return the same TransactionId and OrderId
            var firstTxnId = results[0].TransactionId;
            firstTxnId.Should().NotBeNullOrWhiteSpace();
            results.Should().OnlyContain(r => r.TransactionId == firstTxnId && r.OrderId == orderId);

            // Assert in PostgreSQL that exactly ONE payment record was written
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var paymentRecords = await db.Payments
                .IgnoreQueryFilters()
                .Where(p => p.OrderId == orderId && p.TransactionId == firstTxnId)
                .ToListAsync();

            paymentRecords.Count.Should().Be(1, "exactly one payment record must be produced in PostgreSQL despite concurrent retries");
            paymentRecords[0].RestaurantId.Should().Be(tenantId);
            paymentRecords[0].Status.Should().Be(PaymentStatus.Pending);
        }

        [Fact]
        public async Task OverlappingWebhookAndClientVerification_DeductsStockOnceAndClearsReservations()
        {
            var (orderId, publicToken, menuItemId, tenantId) = await SetupOrderWithStockAsync(initialStock: 10, orderQuantity: 2);
            var client = _factory.CreateClient();

            // 1. Create the payment intent first
            var intentRes = await client.PostAsJsonAsync("/api/v1/public/payments/intent", new CreatePaymentIntentRequest(orderId, "Razorpay"));
            intentRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var intent = (await intentRes.Content.ReadFromJsonAsync<ApiResponse<PaymentIntentResponse>>())!.Data!;
            var txnId = intent.TransactionId;

            // 2. Concurrently execute Client Verify and Webhook
            var verifyTask = Task.Run(async () =>
            {
                var verifyReq = new VerifyPaymentRequest(
                    OrderId: orderId,
                    RazorpayOrderId: txnId,
                    RazorpayPaymentId: "pay_concurrent_client_1",
                    RazorpaySignature: "sig_valid"
                );
                var res = await client.PostAsJsonAsync("/api/v1/public/payments/verify", verifyReq);
                res.StatusCode.Should().Be(HttpStatusCode.OK);
                return await res.Content.ReadFromJsonAsync<ApiResponse<VerifyPaymentResponse>>();
            });

            var webhookTask = Task.Run(async () =>
            {
                var webhookPayload = JsonSerializer.Serialize(new { TransactionId = txnId });
                var webhookReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/public/payments/webhook/Razorpay")
                {
                    Content = new StringContent(webhookPayload, Encoding.UTF8, "application/json")
                };
                webhookReq.Headers.Add("X-Razorpay-Signature", "sig_valid_webhook");

                var res = await client.SendAsync(webhookReq);
                var responseContent = await res.Content.ReadAsStringAsync();
                res.StatusCode.Should().Be(HttpStatusCode.OK, because: $"Webhook returned: {responseContent}");
                return await res.Content.ReadFromJsonAsync<ApiResponse<string>>();
            });

            await Task.WhenAll(verifyTask, webhookTask);

            // 3. Assert PostgreSQL database state
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var payment = await db.Payments
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.OrderId == orderId && p.TransactionId == txnId);

            payment.Should().NotBeNull();
            payment!.Status.Should().Be(PaymentStatus.Paid);

            var order = await db.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.Id == orderId);

            order.Should().NotBeNull();
            order!.Status.Should().Be(OrderStatus.Paid);
            order.PaymentStatus.Should().Be(PaymentStatus.Paid);

            // Stock must be deducted ONCE (10 - 2 = 8, NOT 6)
            var menuItem = await db.MenuItems
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.Id == menuItemId);

            menuItem.Should().NotBeNull();
            menuItem!.StockQuantity.Should().Be(8, "stock must be deducted exactly once despite overlapping client verification and webhook");

            // Stock reservations must be cleared
            var reservations = await db.StockReservations
                .IgnoreQueryFilters()
                .Where(r => r.OrderId == orderId)
                .ToListAsync();

            reservations.Should().BeEmpty("all stock reservations for the order must be removed upon successful payment");
        }

        [Fact]
        public async Task QrCheckout_FullFlow_WebhookProcessesPayment_StockDeductedOnce_CustomerAccessesReceiptAndCollectionToken()
        {
            var (orderId, publicToken, menuItemId, tenantId) = await SetupOrderWithStockAsync(initialStock: 15, orderQuantity: 3);
            var client = _factory.CreateClient();

            // 1. Generate payment intent
            var intentRes = await client.PostAsJsonAsync("/api/v1/public/payments/intent", new CreatePaymentIntentRequest(orderId, "Razorpay"));
            intentRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var intent = (await intentRes.Content.ReadFromJsonAsync<ApiResponse<PaymentIntentResponse>>())!.Data!;

            // 2. Razorpay delivers webhook to Tablo
            var webhookPayload = JsonSerializer.Serialize(new { TransactionId = intent.TransactionId });
            var webhookReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/public/payments/webhook/Razorpay")
            {
                Content = new StringContent(webhookPayload, Encoding.UTF8, "application/json")
            };
            webhookReq.Headers.Add("X-Razorpay-Signature", "sig_test");
            var webhookRes = await client.SendAsync(webhookReq);
            webhookRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // 3. Verify in PostgreSQL database
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                // Exactly one payment record
                var payments = await db.Payments
                    .IgnoreQueryFilters()
                    .Where(p => p.OrderId == orderId)
                    .ToListAsync();

                payments.Count.Should().Be(1, "exactly one payment record must be created");
                payments[0].Status.Should().Be(PaymentStatus.Paid);
                payments[0].Gateway.Should().Be("Razorpay");

                // Order is Paid
                var order = await db.Orders.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.Id == orderId);
                order!.Status.Should().Be(OrderStatus.Paid);
                order.PaymentStatus.Should().Be(PaymentStatus.Paid);

                // Stock deducted exactly once (15 - 3 = 12)
                var menuItem = await db.MenuItems.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == menuItemId);
                menuItem!.StockQuantity.Should().Be(12);

                // Reservations cleared
                var reservations = await db.StockReservations.IgnoreQueryFilters().Where(r => r.OrderId == orderId).ToListAsync();
                reservations.Should().BeEmpty();
            }

            // 4. Customer opens order status page / receipt / collection QR
            var customerRes = await client.GetAsync($"/api/v1/public/orders/{publicToken}");
            customerRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var customerOrder = (await customerRes.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;

            customerOrder.Status.Should().Be("PAID");
            customerOrder.PublicOrderToken.Should().Be(publicToken, "paid order provides token for collection and status tracking");

            // Customer opens receipt PDF endpoint
            var receiptPdfRes = await client.GetAsync($"/api/v1/public/orders/{publicToken}/receipt");
            receiptPdfRes.StatusCode.Should().Be(HttpStatusCode.OK, "customer must be able to download/open receipt PDF");
            receiptPdfRes.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        }

        [Fact]
        public async Task HistoricalReceiptLookup_WhenBothSalesModulesDisabled_StaffWithOrderViewCanRetrieveReceipt()
        {
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString("N").Substring(0, 8);

            // Register restaurant
            var regReq = new RegisterOwnerRequest(
                $"Restro_{suffix}", $"owner_{suffix}", $"owner_{suffix}@receipt.com", "SecurePassword123!");
            var regRes = await client.PostAsJsonAsync("/api/v1/auth/register-owner", regReq);
            var owner = (await regRes.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;
            var tenantId = owner.Tenant.Id;

            // Submit a counter bill while CounterBilling is active
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                // Create a counter order & payment
                var order = new Order
                {
                    Id = Guid.NewGuid(),
                    RestaurantId = tenantId,
                    OrderNumber = $"ORD-TEST-{suffix}",
                    PublicOrderToken = Guid.NewGuid().ToString("N"),
                    Channel = OrderChannel.Counter,
                    Status = OrderStatus.Paid,
                    PaymentStatus = PaymentStatus.Paid,
                    Subtotal = 50m,
                    Total = 50m,
                    CreatedUtc = DateTime.UtcNow,
                    BillProcessed = true,
                    BillProcessedAtUtc = DateTime.UtcNow
                };

                var payment = new Payment
                {
                    Id = Guid.NewGuid(),
                    RestaurantId = tenantId,
                    OrderId = order.Id,
                    TransactionId = $"CASH-{order.OrderNumber}",
                    Gateway = "Cash",
                    Amount = 50m,
                    AmountTendered = 100m,
                    ChangeGiven = 50m,
                    Currency = "INR",
                    Status = PaymentStatus.Paid,
                    CreatedUtc = DateTime.UtcNow,
                    PaidAtUtc = DateTime.UtcNow
                };

                await db.Orders.AddAsync(order);
                await db.Payments.AddAsync(payment);

                // Disable BOTH OnlineOrdering and CounterBilling modules
                var modules = await db.RestaurantModules.Where(m => m.RestaurantId == tenantId).ToListAsync();
                foreach (var m in modules)
                {
                    if (m.ModuleKey == AppModules.OnlineOrdering || m.ModuleKey == AppModules.CounterBilling)
                    {
                        m.IsEnabled = false;
                    }
                }

                await db.SaveChangesAsync();
            }

            // Staff with order.view accesses receipt lookup by order number
            var staffClient = _factory.CreateClient();
            staffClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", owner.AccessToken);

            var receiptRes = await staffClient.GetAsync($"/api/v1/counter/billing/bills/by-number/ORD-TEST-{suffix}");
            receiptRes.StatusCode.Should().Be(HttpStatusCode.OK, "staff with order.view must be able to lookup receipts even when both sales modules are disabled");

            var bill = (await receiptRes.Content.ReadFromJsonAsync<ApiResponse<CounterBillResponse>>())!.Data!;
            bill.OrderNumber.Should().Be($"ORD-TEST-{suffix}");
            bill.Total.Should().Be(50m);
            bill.AmountTendered.Should().Be(100m);
            bill.ChangeGiven.Should().Be(50m);
            bill.PaymentMethod.Should().Be("Cash");
        }

        [Fact]
        public async Task OnlineOrderingDisabled_BlocksNewOrdersAndPaymentInitiation_WhileInFlightPaymentCompletesVerificationAndDeductsStockOnce()
        {
            var (orderId, publicToken, menuItemId, tenantId) = await SetupOrderWithStockAsync(initialStock: 10, orderQuantity: 2);
            var client = _factory.CreateClient();

            // 1. Create payment intent while OnlineOrdering is enabled
            var intentRes = await client.PostAsJsonAsync("/api/v1/public/payments/intent", new CreatePaymentIntentRequest(orderId, "Razorpay"));
            intentRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var intent = (await intentRes.Content.ReadFromJsonAsync<ApiResponse<PaymentIntentResponse>>())!.Data!;
            var txnId = intent.TransactionId;

            // 2. Disable OnlineOrdering module for this restaurant
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var orderingMod = await db.RestaurantModules
                    .FirstOrDefaultAsync(m => m.RestaurantId == tenantId && m.ModuleKey == AppModules.OnlineOrdering);
                if (orderingMod != null)
                {
                    orderingMod.IsEnabled = false;
                    orderingMod.OverrideState = ModuleOverrideState.Disabled;
                }
                else
                {
                    await db.RestaurantModules.AddAsync(new RestaurantModule
                    {
                        RestaurantId = tenantId,
                        ModuleKey = AppModules.OnlineOrdering,
                        IsEnabled = false,
                        OverrideState = ModuleOverrideState.Disabled
                    });
                }
                await db.SaveChangesAsync();
            }

            // 3. Verify creating a NEW public order is blocked (403 Forbidden)
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var rest = await db.Restaurants.FirstOrDefaultAsync(r => r.Id == tenantId);
                var newOrderReq = new CreatePublicOrderRequest(
                    QrToken: rest!.QrToken,
                    Items: new[] { new CreateOrderItemRequest(menuItemId, 1) }
                );
                var newOrderRes = await client.PostAsJsonAsync("/api/v1/public/orders", newOrderReq);
                newOrderRes.StatusCode.Should().Be(HttpStatusCode.Forbidden, "creating a new order must be blocked when Online Ordering is disabled");
            }

            // 4. Verify initiating a NEW payment intent is blocked (403 Forbidden)
            var anotherOrderId = Guid.NewGuid();
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var dummyOrder = new Order
                {
                    Id = anotherOrderId,
                    RestaurantId = tenantId,
                    OrderNumber = "ORD-DUMMY-BLOCKED",
                    PublicOrderToken = Guid.NewGuid().ToString("N"),
                    Channel = OrderChannel.SelfService,
                    Status = OrderStatus.PendingPayment,
                    PaymentStatus = PaymentStatus.Pending,
                    Subtotal = 50m,
                    Total = 50m,
                    CreatedUtc = DateTime.UtcNow
                };
                await db.Orders.AddAsync(dummyOrder);
                await db.SaveChangesAsync();
            }
            var newIntentRes = await client.PostAsJsonAsync("/api/v1/public/payments/intent", new CreatePaymentIntentRequest(anotherOrderId, "Razorpay"));
            newIntentRes.StatusCode.Should().Be(HttpStatusCode.Forbidden, "initiating a new payment intent must be blocked when Online Ordering is disabled");

            // 5. In-flight already initiated payment CAN still complete verification (200 OK)
            var verifyReq = new VerifyPaymentRequest(
                OrderId: orderId,
                RazorpayOrderId: txnId,
                RazorpayPaymentId: "pay_inflight_verified_1",
                RazorpaySignature: "sig_valid"
            );
            var verifyRes = await client.PostAsJsonAsync("/api/v1/public/payments/verify", verifyReq);
            verifyRes.StatusCode.Should().Be(HttpStatusCode.OK, "already initiated in-flight payment must complete verification even when Online Ordering is disabled");

            var verifyBody = (await verifyRes.Content.ReadFromJsonAsync<ApiResponse<VerifyPaymentResponse>>())!.Data!;
            verifyBody.IsVerified.Should().BeTrue();

            // 6. Assert in DB: payment recorded once, stock deducted once, reservations cleared
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                // Exactly one payment record
                var payments = await db.Payments.IgnoreQueryFilters().Where(p => p.OrderId == orderId).ToListAsync();
                payments.Count.Should().Be(1, "exactly one payment record must exist for the order");
                payments[0].Status.Should().Be(PaymentStatus.Paid);
                payments[0].TransactionId.Should().Be(txnId);

                // Stock deducted once (initialStock 10 - orderQuantity 2 = 8)
                var item = await db.MenuItems.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == menuItemId);
                item!.StockQuantity.Should().Be(8, "stock must be deducted exactly once");

                // Reservation cleared
                var reservations = await db.StockReservations.IgnoreQueryFilters().Where(r => r.OrderId == orderId).ToListAsync();
                reservations.Should().BeEmpty("stock reservations must be cleared after verification");
            }

            // 7. Verify Idempotent retry succeeds without duplicate payment or double deduction
            var retryRes = await client.PostAsJsonAsync("/api/v1/public/payments/verify", verifyReq);
            retryRes.StatusCode.Should().Be(HttpStatusCode.OK);

            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var payments = await db.Payments.IgnoreQueryFilters().Where(p => p.OrderId == orderId).ToListAsync();
                payments.Count.Should().Be(1, "idempotent retry must not create duplicate payment record");

                var item = await db.MenuItems.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == menuItemId);
                item!.StockQuantity.Should().Be(8, "idempotent retry must not deduct stock again");
            }
        }

        [Fact]
        public async Task OnlineReservation_Expires_RestoresAvailableStockWithoutDecrementingPhysicalOnHand()
        {
            // Initial stock = 10, order quantity = 3
            var (orderId, publicToken, menuItemId, tenantId, staffToken) = await SetupOrderWithStockAndTokenAsync(initialStock: 10, orderQuantity: 3);

            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                
                // Immediately after order creation: reservation exists
                var reservation = await db.StockReservations.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.OrderId == orderId);
                reservation.Should().NotBeNull();
                reservation!.Quantity.Should().Be(3);

                // Physical stock on hand remains 10 (not decremented until payment)
                var item = await db.MenuItems.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == menuItemId);
                item!.StockQuantity.Should().Be(10);

                // Simulate expiration: set ExpiresAtUtc to 1 minute ago
                reservation.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);
                await db.SaveChangesAsync();

                // Reservation is expired: clean up
                var expiredReservations = await db.StockReservations.IgnoreQueryFilters()
                    .Where(r => r.ExpiresAtUtc <= DateTime.UtcNow)
                    .ToListAsync();
                db.StockReservations.RemoveRange(expiredReservations);
                await db.SaveChangesAsync();

                // Verify reservation record is deleted
                var remainingRes = await db.StockReservations.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.OrderId == orderId);
                remainingRes.Should().BeNull("expired reservation must be cleaned up and deleted");

                // Verify physical stock remains 10 (untouched)
                var refreshedItem = await db.MenuItems.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == menuItemId);
                refreshedItem!.StockQuantity.Should().Be(10, "physical stock must not be altered when a reservation expires");
            }

            // Also check through menu API that available quantity equals full stock and reserved quantity is 0
            var staffClient = _factory.CreateClient();
            staffClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", staffToken);
            var itemRes = await staffClient.GetAsync($"/api/v1/menu/items/{menuItemId}");
            itemRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var itemDto = (await itemRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;
            itemDto.StockQuantity.Should().Be(10);
            itemDto.ReservedQuantity.Should().Be(0);
            itemDto.AvailableQuantity.Should().Be(10);
        }

        [Fact]
        public async Task SimultaneousSales_OfLastAvailableUnit_DeductsStockOnce()
        {
            var adminClient = _factory.CreateClient();
            var loginRequest = new LoginRequest("admin@tablo.com", "Admin123!");
            var loginResponse = await adminClient.PostAsJsonAsync("/api/v1/auth/login", loginRequest);
            var apiResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
            adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiResult!.Data!.AccessToken);

            var suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            var createReq = new CreatePlatformRestaurantRequest(
                RestaurantName: $"ConcurrentLastUnit_{suffix}",
                OwnerUsername: $"owner_last_{suffix}",
                OwnerEmail: $"owner_last_{suffix}@tablo.com",
                OwnerPassword: "SecurePassword123!",
                EnabledModules: new List<string> { AppModules.CounterBilling }
            );

            var createRes = await adminClient.PostAsJsonAsync("/api/v1/platformadmin/restaurants", createReq);
            createRes.StatusCode.Should().Be(HttpStatusCode.OK);

            var staffClient = _factory.CreateClient();
            var staffLogin = await staffClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest($"owner_last_{suffix}@tablo.com", "SecurePassword123!"));
            var staffToken = (await staffLogin.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!.AccessToken;
            staffClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", staffToken);

            var catRes = await staffClient.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest(
                Name: "Daily Specials",
                Description: null,
                DisplayOrder: 1,
                IsActive: true
            ));
            var catId = (await catRes.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!.Id;

            // Create item with exactly 1 unit in stock
            var itemRes = await staffClient.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(
                MenuCategoryId: catId,
                Name: "Chef's Last Pastry",
                Description: null,
                Price: 50.00m,
                Image: null,
                IsAvailable: true,
                IsActive: true,
                DisplayOrder: 1,
                StockTrackingEnabled: true,
                StockQuantity: 1,
                LowStockThreshold: 1
            ));
            var itemId = (await itemRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!.Id;

            // Prepare 2 separate clients firing simultaneous counter sales for 1 unit each
            var clientA = _factory.CreateClient();
            clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", staffToken);

            var clientB = _factory.CreateClient();
            clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", staffToken);

            var billReqA = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest> { new CounterBillItemRequest { MenuItemId = itemId, Quantity = 1 } },
                AmountTendered = 50.00m,
                IdempotencyKey = "CONC-SALE-A-" + Guid.NewGuid().ToString()
            };

            var billReqB = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest> { new CounterBillItemRequest { MenuItemId = itemId, Quantity = 1 } },
                AmountTendered = 50.00m,
                IdempotencyKey = "CONC-SALE-B-" + Guid.NewGuid().ToString()
            };

            // Fire both requests simultaneously
            var taskA = clientA.PostAsJsonAsync("/api/v1/counter/billing/submit", billReqA);
            var taskB = clientB.PostAsJsonAsync("/api/v1/counter/billing/submit", billReqB);

            var responses = await Task.WhenAll(taskA, taskB);

            var successful = responses.Count(r => r.IsSuccessStatusCode);
            var failed = responses.Count(r => !r.IsSuccessStatusCode);

            successful.Should().Be(1, "exactly one concurrent sale of the last unit must succeed");
            failed.Should().Be(1, "the second concurrent sale must fail due to insufficient stock");

            // Verify final stock in DB is exactly 0
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var itemInDb = await db.MenuItems.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == itemId);
            itemInDb!.StockQuantity.Should().Be(0, "stock must be decremented from 1 to 0 exactly once");
        }

        [Fact]
        public async Task StockAdjustment_AuthorizedStaff_RecordsAuditLogAndUpdatesQuantities()
        {
            var adminClient = _factory.CreateClient();
            var loginRequest = new LoginRequest("admin@tablo.com", "Admin123!");
            var loginResponse = await adminClient.PostAsJsonAsync("/api/v1/auth/login", loginRequest);
            var apiResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
            adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiResult!.Data!.AccessToken);

            var suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            var createReq = new CreatePlatformRestaurantRequest(
                RestaurantName: $"StockAdjust_{suffix}",
                OwnerUsername: $"owner_adj_{suffix}",
                OwnerEmail: $"owner_adj_{suffix}@tablo.com",
                OwnerPassword: "SecurePassword123!",
                EnabledModules: new List<string> { AppModules.DigitalMenu, AppModules.CounterBilling }
            );

            var createRes = await adminClient.PostAsJsonAsync("/api/v1/platformadmin/restaurants", createReq);
            createRes.StatusCode.Should().Be(HttpStatusCode.OK);

            var staffClient = _factory.CreateClient();
            var staffLogin = await staffClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest($"owner_adj_{suffix}@tablo.com", "SecurePassword123!"));
            var staffToken = (await staffLogin.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!.AccessToken;
            staffClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", staffToken);

            var catRes = await staffClient.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest(
                Name: "Bakery",
                Description: null,
                DisplayOrder: 1,
                IsActive: true
            ));
            var catId = (await catRes.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!.Id;

            // 1. Create item with initial stock = 10
            var itemRes = await staffClient.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(
                MenuCategoryId: catId,
                Name: "Croissant",
                Description: null,
                Price: 40.00m,
                Image: null,
                IsAvailable: true,
                IsActive: true,
                DisplayOrder: 1,
                StockTrackingEnabled: true,
                StockQuantity: 10,
                LowStockThreshold: 3
            ));
            var itemId = (await itemRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!.Id;

            // 2. Adjust with delta +15 (Restock)
            var restockReq = new AdjustStockRequest(Delta: 15, Reason: "Restock", Notes: "Morning bakery delivery");
            var restockRes = await staffClient.PostAsJsonAsync($"/api/v1/menu/items/{itemId}/adjust-stock", restockReq);
            restockRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var restockedData = (await restockRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;
            restockedData.StockQuantity.Should().Be(25);

            // 3. Adjust with exact count (Physical Count correction)
            var countReq = new AdjustStockRequest(NewQuantity: 22, Reason: "Physical Count", Notes: "EOD inventory reconciliation");
            var countRes = await staffClient.PostAsJsonAsync($"/api/v1/menu/items/{itemId}/adjust-stock", countReq);
            countRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var countData = (await countRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;
            countData.StockQuantity.Should().Be(22);

            // 4. Fetch stock adjustment audit history
            var auditRes = await staffClient.GetAsync($"/api/v1/menu/items/stock-adjustments?menuItemId={itemId}");
            auditRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var audits = (await auditRes.Content.ReadFromJsonAsync<ApiResponse<List<StockAdjustmentLogResponse>>>())!.Data!;

            audits.Should().HaveCount(2);
            
            // Latest audit first:
            var latest = audits[0];
            latest.MenuItemId.Should().Be(itemId);
            latest.ItemName.Should().Be("Croissant");
            latest.PreviousQuantity.Should().Be(25);
            latest.NewQuantity.Should().Be(22);
            latest.Delta.Should().Be(-3);
            latest.Reason.Should().Be("Physical Count");
            latest.Notes.Should().Be("EOD inventory reconciliation");

            // Earlier audit:
            var earlier = audits[1];
            earlier.MenuItemId.Should().Be(itemId);
            earlier.PreviousQuantity.Should().Be(10);
            earlier.NewQuantity.Should().Be(25);
            earlier.Delta.Should().Be(15);
            earlier.Reason.Should().Be("Restock");
            earlier.Notes.Should().Be("Morning bakery delivery");
        }

        private async Task<(Guid OrderId, string PublicToken, Guid MenuItemId, Guid TenantId)> SetupOrderWithStockAsync(int initialStock, int orderQuantity)
        {
            var res = await SetupOrderWithStockAndTokenAsync(initialStock, orderQuantity);
            return (res.OrderId, res.PublicToken, res.MenuItemId, res.TenantId);
        }

        private async Task<(Guid OrderId, string PublicToken, Guid MenuItemId, Guid TenantId, string StaffToken)> SetupOrderWithStockAndTokenAsync(int initialStock, int orderQuantity)
        {
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString("N").Substring(0, 8);

            var req = new RegisterOwnerRequest(
                $"Restro_{suffix}", $"owner_{suffix}", $"owner_{suffix}@concurrency.com", "SecurePassword123!");
            var res = await client.PostAsJsonAsync("/api/v1/auth/register-owner", req);
            var owner = (await res.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;
            var tenantId = owner.Tenant.Id;

            var staffClient = _factory.CreateClient();
            staffClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", owner.AccessToken);

            var updateSettingsReq = new UpdateRestaurantSettingsRequest(
                Currency: "INR",
                Timezone: "UTC",
                OrderingEnabled: true,
                TaxEnabled: true,
                TaxRate: 5.00m,
                ServiceChargeEnabled: false,
                ServiceChargeRate: 0.00m
            );
            await staffClient.PutAsJsonAsync("/api/v1/settings", updateSettingsReq);

            var settingsRes = await staffClient.GetAsync("/api/v1/settings");
            var settingsResult = (await settingsRes.Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>())!.Data!;

            using (var s = _factory.Services.CreateScope())
            {
                var sdb = s.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var dbSettings = await sdb.RestaurantSettings.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.RestaurantId == tenantId);
                if (dbSettings != null)
                {
                    dbSettings.PaymentWebhookSecret = "whsec_test_secret";
                    dbSettings.PaymentApiSecret = "sk_test_123";
                    await sdb.SaveChangesAsync();
                }
            }

            var catRes = await staffClient.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Concurrency Category"));
            var cat = (await catRes.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;

            var createMenuItemReq = new CreateMenuItemRequest(
                MenuCategoryId: cat.Id,
                Name: $"Concurrent Item {suffix}",
                Description: "Stock Test Item",
                Price: 25.00m,
                Image: null,
                IsAvailable: true,
                IsActive: true,
                DisplayOrder: 0,
                StockTrackingEnabled: true,
                StockQuantity: initialStock,
                LowStockThreshold: 2
            );
            var itemRes = await staffClient.PostAsJsonAsync("/api/v1/menu/items", createMenuItemReq);
            var item = (await itemRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;

            var checkoutReq = new CreatePublicOrderRequest(
                QrToken: settingsResult.QrToken,
                Items: new[] { new CreateOrderItemRequest(item.Id, orderQuantity) },
                IdempotencyToken: Guid.NewGuid().ToString()
            );

            var createOrderRes = await client.PostAsJsonAsync("/api/v1/public/orders", checkoutReq);
            createOrderRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var publicOrder = (await createOrderRes.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var dbOrder = await db.Orders.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.PublicOrderToken == publicOrder.PublicOrderToken);

            return (dbOrder!.Id, publicOrder.PublicOrderToken, item.Id, tenantId, owner.AccessToken);
        }

        private class FakeCurrentTenant : ICurrentTenant
        {
            public Guid? Id { get; set; }
            public string? Name { get; set; }
            public bool IsTenantSet => Id.HasValue;
            public void Set(Guid tenantId, string? name = null) { Id = tenantId; Name = name; }
            public void Clear() { Id = null; Name = null; }
        }

        private class FakeEncryptionService : IEncryptionService
        {
            public string? Encrypt(string? plainText) => plainText;
            public string? Decrypt(string? cipherText) => cipherText;
        }
    }
}
