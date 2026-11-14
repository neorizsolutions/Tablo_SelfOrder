using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Payments;
using Tablo.Application.Services;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;
using Tablo.Infrastructure.Persistence;
using Xunit;

namespace Tablo.UnitTests
{
    public class PaymentServiceUnitTests : IDisposable
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly FakeCurrentTenant _fakeTenant;
        private readonly PaymentService _paymentService;
        private readonly FakePaymentProviderFactory _providerFactory;

        public PaymentServiceUnitTests()
        {
            _fakeTenant = new FakeCurrentTenant();
            _providerFactory = new FakePaymentProviderFactory();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(x => x.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            _dbContext = new ApplicationDbContext(options, _fakeTenant, new FakeEncryptionService());
            _paymentService = new PaymentService(_dbContext, _fakeTenant, _providerFactory, new FakeInventoryNotifier());
        }

        private class FakeInventoryNotifier : IInventoryNotifier
        {
            public Task NotifyAvailabilityChangedAsync(Guid restaurantId, Guid menuItemId, int availableStock, IEnumerable<Tablo.Application.Common.Models.PendingReservation> pendingReservations)
            {
                return Task.CompletedTask;
            }
        }

        private string ComputeSignature(string payload, string secret)
        {
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
            {
                var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
                return Convert.ToHexString(hash).ToLower();
            }
        }

        [Fact]
        public async Task CreatePaymentIntentAsync_ShouldGeneratePendingPaymentIntent_WhenOrderIsValid()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            _fakeTenant.Set(tenantId);

            var order = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-1001",
                Total = 150.00m,
                RestaurantId = tenantId,
                Status = OrderStatus.PendingPayment,
                PaymentStatus = PaymentStatus.Pending
            };

            await _dbContext.Orders.AddAsync(order);
            
            var settings = new RestaurantSettings
            {
                RestaurantId = tenantId,
                Currency = "INR"
            };
            await _dbContext.RestaurantSettings.AddAsync(settings);
            
            await _dbContext.SaveChangesAsync();

            // Act
            var result = await _paymentService.CreatePaymentIntentAsync(order.Id, "MockGateway");

            // Assert
            result.Should().NotBeNull();
            result.OrderId.Should().Be(order.Id);
            result.Amount.Should().Be(150.00m);
            result.Gateway.Should().Be("MockGateway");
            result.Status.Should().Be("Pending");
            result.TransactionId.Should().StartWith("TXN_");

            var payment = await _dbContext.Payments.FirstOrDefaultAsync(p => p.OrderId == order.Id);
            payment.Should().NotBeNull();
            payment!.Status.Should().Be(PaymentStatus.Pending);
            payment.TransactionId.Should().Be(result.TransactionId);
        }

        [Fact]
        public async Task CreatePaymentIntentAsync_WhenSameTransactionIdAlreadyExists_DoesNotCreateDuplicatePaymentRecord()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            _fakeTenant.Set(tenantId);
            _providerFactory.Provider.FixedTransactionId = "TXN_RETRY_IDEMPOTENT_123";

            var order = new Order
            {
                Id = Guid.NewGuid(),
                Total = 150.00m,
                RestaurantId = tenantId,
                Status = OrderStatus.PendingPayment,
                PaymentStatus = PaymentStatus.Pending
            };
            var settings = new RestaurantSettings
            {
                RestaurantId = tenantId,
                Currency = "INR"
            };

            await _dbContext.Orders.AddAsync(order);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.SaveChangesAsync();

            // Act 1: Initial creation
            var res1 = await _paymentService.CreatePaymentIntentAsync(order.Id, "MockGateway");

            // Act 2: Retry returning the exact same underlying transaction ID
            var res2 = await _paymentService.CreatePaymentIntentAsync(order.Id, "MockGateway");

            // Assert: Exactly 1 payment row exists in the database
            res1.TransactionId.Should().Be("TXN_RETRY_IDEMPOTENT_123");
            res2.TransactionId.Should().Be("TXN_RETRY_IDEMPOTENT_123");

            var payments = await _dbContext.Payments.Where(p => p.TransactionId == "TXN_RETRY_IDEMPOTENT_123").ToListAsync();
            payments.Should().HaveCount(1);
        }

        [Fact]
        public async Task ProcessWebhookAsync_ShouldUpdatePaymentAndOrderToPaid_WhenSignatureAndPayloadAreValid()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            _fakeTenant.Set(tenantId);

            var settings = new RestaurantSettings
            {
                RestaurantId = tenantId,
                PaymentWebhookSecret = "webhook_secret_key"
            };

            var order = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-1002",
                Total = 250.00m,
                RestaurantId = tenantId,
                Status = OrderStatus.PendingPayment,
                PaymentStatus = PaymentStatus.Pending
            };

            var payment = new Payment
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                TransactionId = "TXN_TEST12345",
                Amount = 250.00m,
                Status = PaymentStatus.Pending,
                RestaurantId = tenantId
            };

            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.Orders.AddAsync(order);
            await _dbContext.Payments.AddAsync(payment);
            await _dbContext.SaveChangesAsync();

            var rawPayload = "{\"transactionId\":\"TXN_TEST12345\",\"status\":\"success\"}";
            var headers = new Dictionary<string, string>
            {
                { "X-Webhook-Signature", "valid_signature" }
            };

            // Act
            await _paymentService.ProcessWebhookAsync("MockGateway", rawPayload, headers);

            // Assert
            var updatedPayment = await _dbContext.Payments.FindAsync(payment.Id);
            updatedPayment.Should().NotBeNull();
            updatedPayment!.Status.Should().Be(PaymentStatus.Paid);

            var updatedOrder = await _dbContext.Orders.FindAsync(order.Id);
            updatedOrder.Should().NotBeNull();
            updatedOrder!.PaymentStatus.Should().Be(PaymentStatus.Paid);
            updatedOrder.Status.Should().Be(OrderStatus.Paid); 
        }

        [Fact]
        public async Task ProcessWebhookAsync_ShouldThrowException_WhenSignatureIsInvalid()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            _fakeTenant.Set(tenantId);

            var settings = new RestaurantSettings
            {
                RestaurantId = tenantId,
                PaymentWebhookSecret = "webhook_secret_key"
            };

            var order = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-TEST54321",
                Total = 100m,
                RestaurantId = tenantId
            };

            var payment = new Payment
            {
                OrderId = order.Id,
                TransactionId = "TXN_TEST54321",
                Status = PaymentStatus.Pending,
                RestaurantId = tenantId
            };

            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.Orders.AddAsync(order);
            await _dbContext.Payments.AddAsync(payment);
            await _dbContext.SaveChangesAsync();

            var rawPayload = "{\"transactionId\":\"TXN_TEST54321\",\"status\":\"success\"}";
            var headers = new Dictionary<string, string>
            {
                { "X-Webhook-Signature", "wrong_signature_hash" } // Fails the mock validation
            };

            // Act & Assert
            Func<Task> action = () => _paymentService.ProcessWebhookAsync("MockGateway", rawPayload, headers);
            await action.Should().ThrowAsync<DomainException>()
                .WithMessage("Cryptographic webhook signature mismatch.");
        }

        [Fact]
        public async Task ProcessWebhookAsync_ShouldBeIdempotent_WhenPaymentIsAlreadyPaid()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            _fakeTenant.Set(tenantId);

            var order = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-ALREADY_PAID",
                Total = 100m,
                RestaurantId = tenantId
            };

            var payment = new Payment
            {
                OrderId = order.Id,
                TransactionId = "TXN_ALREADY_PAID",
                Status = PaymentStatus.Paid,
                RestaurantId = tenantId
            };

            await _dbContext.Orders.AddAsync(order);
            await _dbContext.Payments.AddAsync(payment);
            await _dbContext.SaveChangesAsync();

            var rawPayload = "{\"transactionId\":\"TXN_ALREADY_PAID\",\"status\":\"success\"}";
            var headers = new Dictionary<string, string>();

            // Act & Assert
            // Should exit cleanly without executing validation signature checks
            Func<Task> action = () => _paymentService.ProcessWebhookAsync("MockGateway", rawPayload, headers);
            await action.Should().NotThrowAsync();
        }

        [Fact]
        public async Task VerifyPaymentAsync_ValidSignature_ShouldMarkOrderPaid()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            // EF InMemory requires tenant to be set for queries to work even with IgnoreQueryFilters.
            // In production, this is a public endpoint (no auth), but real Postgres ignores filters correctly.
            _fakeTenant.Set(tenantId);

            var razorpayOrderId = "order_test_abc123";

            var order = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-VERIFY-001",
                PublicOrderToken = Guid.NewGuid().ToString(),
                Total = 300.00m,
                RestaurantId = tenantId,
                Status = OrderStatus.PendingPayment,
                PaymentStatus = PaymentStatus.Pending
            };

            var payment = new Payment
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                TransactionId = razorpayOrderId,
                Amount = 300.00m,
                Currency = "INR",
                Status = PaymentStatus.Pending,
                RestaurantId = tenantId
            };

            var settings = new RestaurantSettings
            {
                RestaurantId = tenantId,
                PaymentApiKey = "rzp_test_key",
                PaymentApiSecret = "secret_for_hmac",
                Currency = "INR"
            };

            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.Orders.AddAsync(order);
            await _dbContext.Payments.AddAsync(payment);
            await _dbContext.SaveChangesAsync();

            var request = new VerifyPaymentRequest(
                OrderId: order.Id,
                RazorpayOrderId: razorpayOrderId,
                RazorpayPaymentId: "pay_test_xyz",
                RazorpaySignature: "valid_signature" // FakePaymentProvider accepts "valid_signature"
            );

            // Act
            var result = await _paymentService.VerifyPaymentAsync(request);

            // Assert
            result.IsVerified.Should().BeTrue();
            result.OrderId.Should().Be(order.Id);
            result.PublicOrderToken.Should().Be(order.PublicOrderToken);
            result.Amount.Should().Be(300.00m);

            var updatedOrder = await _dbContext.Orders.FindAsync(order.Id);
            updatedOrder!.Status.Should().Be(OrderStatus.Paid);
            updatedOrder.PaymentStatus.Should().Be(PaymentStatus.Paid);
        }

        [Fact]
        public async Task VerifyPaymentAsync_InvalidSignature_ShouldThrowDomainException()
        {
            // Arrange — public endpoint
            var tenantId = Guid.NewGuid();
            _fakeTenant.Set(tenantId); // Required for EF InMemory compatibility

            var razorpayOrderId = "order_test_invalid";

            var order = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-VERIFY-BAD",
                PublicOrderToken = Guid.NewGuid().ToString(),
                Total = 100.00m,
                RestaurantId = tenantId,
                Status = OrderStatus.PendingPayment,
                PaymentStatus = PaymentStatus.Pending
            };

            var payment = new Payment
            {
                OrderId = order.Id,
                TransactionId = razorpayOrderId,
                Amount = 100.00m,
                Currency = "INR",
                Status = PaymentStatus.Pending,
                RestaurantId = tenantId
            };

            var settings = new RestaurantSettings
            {
                RestaurantId = tenantId,
                PaymentApiKey = "rzp_test_key",
                PaymentApiSecret = "secret_for_hmac",
                Currency = "INR"
            };

            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.Orders.AddAsync(order);
            await _dbContext.Payments.AddAsync(payment);
            await _dbContext.SaveChangesAsync();

            var request = new VerifyPaymentRequest(
                OrderId: order.Id,
                RazorpayOrderId: razorpayOrderId,
                RazorpayPaymentId: "pay_test_xyz",
                RazorpaySignature: "INVALID_SIGNATURE" // FakePaymentProvider rejects this
            );

            // Act & Assert
            Func<Task> action = () => _paymentService.VerifyPaymentAsync(request);
            await action.Should().ThrowAsync<DomainException>()
                .WithMessage("*signature verification failed*");

            // Order must NOT be marked as Paid
            var unchangedOrder = await _dbContext.Orders.FindAsync(order.Id);
            unchangedOrder!.Status.Should().Be(OrderStatus.PendingPayment);
        }

        [Fact]
        public async Task VerifyPaymentAsync_AlreadyPaid_ShouldBeIdempotent()
        {
            // Arrange — order already paid (e.g., webhook fired before /verify was called)
            var tenantId = Guid.NewGuid();
            _fakeTenant.Set(tenantId); // Required for EF InMemory compatibility

            var order = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = "ORD-PAID-IDEM",
                PublicOrderToken = Guid.NewGuid().ToString(),
                Total = 200.00m,
                RestaurantId = tenantId,
                Status = OrderStatus.Paid,
                PaymentStatus = PaymentStatus.Paid
            };

            var payment = new Payment
            {
                OrderId = order.Id,
                TransactionId = "pay_already_done",
                Amount = 200.00m,
                Currency = "INR",
                Status = PaymentStatus.Paid,
                RestaurantId = tenantId
            };

            var settings = new RestaurantSettings { RestaurantId = tenantId, Currency = "INR" };
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.Orders.AddAsync(order);
            await _dbContext.Payments.AddAsync(payment);
            await _dbContext.SaveChangesAsync();

            var request = new VerifyPaymentRequest(
                OrderId: order.Id,
                RazorpayOrderId: "order_abc",
                RazorpayPaymentId: "pay_already_done",
                RazorpaySignature: "any_signature"
            );

            // Act
            var result = await _paymentService.VerifyPaymentAsync(request);

            // Assert — returns success without re-verifying
            result.IsVerified.Should().BeTrue();
            result.Amount.Should().Be(200.00m);

            var unchangedOrder = await _dbContext.Orders.FindAsync(order.Id);
            unchangedOrder!.Status.Should().Be(OrderStatus.Paid);
        }

        public void Dispose()
        {
            _dbContext.Dispose();
        }

        private class FakePaymentProviderFactory : IPaymentProviderFactory
        {
            public FakePaymentProvider Provider { get; } = new FakePaymentProvider();

            public IPaymentProvider GetProvider(string gatewayName)
            {
                return Provider;
            }
        }

        private class FakePaymentProvider : IPaymentProvider
        {
            public string GatewayName => "MockGateway";
            public string? FixedTransactionId { get; set; }

            public Task<PaymentIntentResponse> CreatePaymentIntentAsync(Order order, RestaurantSettings settings, CancellationToken cancellationToken = default)
            {
                var txnId = FixedTransactionId ?? $"TXN_{Guid.NewGuid()}";
                return Task.FromResult(new PaymentIntentResponse(order.Id, txnId, order.Total, settings.Currency, GatewayName, "Pending"));
            }

            public Task<WebhookEventResult> ParseWebhookEventAsync(string payload)
            {
                if (payload.Contains("TXN_TEST12345"))
                    return Task.FromResult(new WebhookEventResult(true, "TXN_TEST12345", "Success"));
                if (payload.Contains("TXN_TEST54321"))
                    return Task.FromResult(new WebhookEventResult(true, "TXN_TEST54321", "Success"));
                if (payload.Contains("TXN_ALREADY_PAID"))
                    return Task.FromResult(new WebhookEventResult(true, "TXN_ALREADY_PAID", "Success"));

                return Task.FromResult(new WebhookEventResult(false, string.Empty, "Ignored"));
            }

            public Task<bool> ValidateWebhookSignatureAsync(string payload, IDictionary<string, string> headers, string secret)
            {
                if (headers.TryGetValue("X-Webhook-Signature", out var signature) && signature == "valid_signature")
                {
                    return Task.FromResult(true);
                }
                return Task.FromResult(false);
            }

            /// <summary>
            /// For unit tests: accepts "valid_signature" and rejects everything else.
            /// </summary>
            public Task<bool> VerifyPaymentSignatureAsync(string gatewayOrderId, string gatewayPaymentId, string signature, string apiSecret)
            {
                return Task.FromResult(signature == "valid_signature");
            }
        }
    }
}
