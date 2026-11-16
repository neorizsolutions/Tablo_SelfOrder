using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Common.Models;
using Tablo.Application.CounterBilling;
using Tablo.Application.PlatformAdmin;
using Tablo.Domain.Common;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;
using Tablo.Infrastructure.Persistence;
using Tablo.Infrastructure.Services;
using Xunit;
using Moq;

namespace Tablo.UnitTests
{
    public class CounterBillingUnitTests : IDisposable
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly FakeCurrentTenant _fakeTenant;
        private readonly FakeCurrentUser _fakeUser;
        private readonly FakeInventoryNotifier _fakeNotifier;
        private readonly RestaurantEntitlementService _entitlementService;
        private readonly CounterBillingService _counterBillingService;

        public CounterBillingUnitTests()
        {
            _fakeTenant = new FakeCurrentTenant();
            _fakeUser = new FakeCurrentUser();
            _fakeNotifier = new FakeInventoryNotifier();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(x => x.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            _dbContext = new ApplicationDbContext(options, _fakeTenant, new FakeEncryptionService());
            _entitlementService = new RestaurantEntitlementService(_dbContext, new FakeAuditLogService());
            var storage = new Mock<IStorageService>();
            storage.Setup(s => s.GetPresignedUrlAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string key, TimeSpan expiry, CancellationToken ct) => "https://images.example/" + key);
            _counterBillingService = new CounterBillingService(_dbContext, _fakeTenant, _fakeUser, _fakeNotifier, storage.Object);
        }

        public void Dispose()
        {
            _dbContext.Dispose();
        }

        private class FakeCurrentTenant : ICurrentTenant
        {
            public Guid? Id { get; set; }
            public bool IsTenantSet => Id.HasValue;
        }

        private class FakeCurrentUser : ICurrentUser
        {
            public Guid? Id { get; set; } = Guid.NewGuid();
            public string? Username { get; set; } = "Cashier John";
            public string? Email { get; set; } = "cashier@restaurant.com";
            public string? Role { get; set; } = "Staff";
            public IReadOnlyList<string> Permissions { get; set; } = new[] { "order.create", "order.view" };
            public bool IsAuthenticated => true;
        }

        private class FakeInventoryNotifier : IInventoryNotifier
        {
            public List<(Guid RestaurantId, Guid MenuItemId, int AvailableStock)> Notifications { get; } = new();

            public Task NotifyAvailabilityChangedAsync(Guid restaurantId, Guid menuItemId, int availableStock, IEnumerable<PendingReservation> pendingReservations)
            {
                Notifications.Add((restaurantId, menuItemId, availableStock));
                return Task.CompletedTask;
            }
        }

        private class FakeEncryptionService : IEncryptionService
        {
            public string? Encrypt(string? plainText) => plainText;
            public string? Decrypt(string? cipherText) => cipherText;
        }

        private class FakeAuditLogService : IAuditLogService
        {
            public Task RecordEventAsync(AuditAction action, Guid? restaurantId = null, string? reason = null, string? details = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task<Tablo.Application.Common.Models.PagedResponse<AuditLogResponse>> GetAuditLogsAsync(GetAuditLogsQuery query, CancellationToken cancellationToken = default)
                => Task.FromResult(new Tablo.Application.Common.Models.PagedResponse<AuditLogResponse>(new List<AuditLogResponse>(), 0, 1, 10));
        }

        private async Task<(Restaurant restaurant, MenuCategory category, MenuItem item, MenuItem modifierItem)> SetupTestDataAsync()
        {
            var restaurantId = Guid.NewGuid();
            _fakeTenant.Id = restaurantId;

            var restaurant = new Restaurant
            {
                Id = restaurantId,
                Name = "The Corner Bistro",
                Address = "123 Main Street",
                Phone = "555-0199",
                IsActive = true,
                CreatedUtc = DateTime.UtcNow
            };
            await _dbContext.Restaurants.AddAsync(restaurant);

            var settings = new RestaurantSettings
            {
                RestaurantId = restaurantId,
                Currency = "INR",
                TaxEnabled = true,
                TaxRate = 5.00m,
                ServiceChargeEnabled = true,
                ServiceChargeRate = 2.00m
            };
            await _dbContext.RestaurantSettings.AddAsync(settings);

            var category = new MenuCategory
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                Name = "Beverages",
                IsActive = true,
                DisplayOrder = 1
            };
            await _dbContext.MenuCategories.AddAsync(category);

            var item = new MenuItem
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                MenuCategoryId = category.Id,
                Name = "Iced Latte",
                Price = 100.00m,
                IsActive = true,
                IsAvailable = true,
                StockTrackingEnabled = true,
                StockQuantity = 20,
                DisplayOrder = 1
            };

            var mod1 = new MenuItemModifier
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                MenuItemId = item.Id,
                Name = "Oat Milk",
                Price = 20.00m,
                IsActive = true
            };
            item.Modifiers.Add(mod1);
            await _dbContext.MenuItems.AddAsync(item);

            await _dbContext.SaveChangesAsync();
            return (restaurant, category, item, item);
        }

        [Fact]
        public async Task CounterMenu_ResolvesStoredImageThroughStorage()
        {
            var seeded = await SetupTestDataAsync();
            seeded.item.Image = "restaurants/test/menu/latte.png";
            await _dbContext.SaveChangesAsync();
            var response = await _counterBillingService.GetCounterMenuAsync();
            response.Categories.SelectMany(c => c.Items).Single().ImageUrl
                .Should().Be("https://images.example/restaurants/test/menu/latte.png");
        }

        [Fact]
        public async Task SubmitCounterBill_ValidRequest_CreatesPaidOrderAndCashPaymentWithCorrectChange()
        {
            var (_, _, item, _) = await SetupTestDataAsync();
            var mod = item.Modifiers.First();

            var request = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest
                    {
                        MenuItemId = item.Id,
                        Quantity = 2,
                        ModifierIds = new List<Guid> { mod.Id }
                    }
                },
                AmountTendered = 300.00m,
                CustomerName = "Alice",
                CustomerPhone = "9876543210",
                IdempotencyKey = Guid.NewGuid().ToString()
            };

            // Act
            var response = await _counterBillingService.SubmitCounterBillAsync(request);

            // Assert
            // Unit Price = 100 + 20 = 120. Subtotal for 2 = 240.
            // Tax 5% = 12.00, Service Charge 2% = 4.80. Total = 256.80.
            // Tendered = 300.00, Change = 43.20.
            response.Should().NotBeNull();
            response.Subtotal.Should().Be(240.00m);
            response.Tax.Should().Be(12.00m);
            response.ServiceCharge.Should().Be(4.80m);
            response.Total.Should().Be(256.80m);
            response.AmountTendered.Should().Be(300.00m);
            response.ChangeGiven.Should().Be(43.20m);
            response.PaymentMethod.Should().Be("Cash");
            response.CashierName.Should().Be("Cashier John");
            response.CustomerName.Should().Be("Alice");
            response.CustomerPhone.Should().Be("9876543210");

            // Verify order in database
            var dbOrder = await _dbContext.Orders.Include(o => o.Payments).FirstOrDefaultAsync(o => o.Id == response.OrderId);
            dbOrder.Should().NotBeNull();
            dbOrder!.Status.Should().Be(OrderStatus.Paid);
            dbOrder.PaymentStatus.Should().Be(PaymentStatus.Paid);
            dbOrder.Channel.Should().Be(OrderChannel.Counter);
            dbOrder.CashierId.Should().Be(_fakeUser.Id);

            var dbPayment = dbOrder.Payments.First();
            dbPayment.Gateway.Should().Be("Cash");
            dbPayment.Amount.Should().Be(256.80m);
            dbPayment.AmountTendered.Should().Be(300.00m);
            dbPayment.ChangeGiven.Should().Be(43.20m);
            dbPayment.CashierId.Should().Be(_fakeUser.Id);

            // Verify stock decremented from 20 to 18
            var dbItem = await _dbContext.MenuItems.FindAsync(item.Id);
            dbItem!.StockQuantity.Should().Be(18);
        }

        [Fact]
        public async Task SubmitCounterBill_InsufficientCash_ThrowsDomainException()
        {
            var (_, _, item, _) = await SetupTestDataAsync();

            var request = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = item.Id, Quantity = 1 }
                },
                AmountTendered = 50.00m, // Item is 100 + tax + sc = 107, 50 is insufficient
                IdempotencyKey = Guid.NewGuid().ToString()
            };

            var act = () => _counterBillingService.SubmitCounterBillAsync(request);
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("*Insufficient cash tendered*");
        }

        [Fact]
        public async Task SubmitCounterBill_UnavailableItem_ThrowsDomainException()
        {
            var (_, _, item, _) = await SetupTestDataAsync();
            item.IsAvailable = false;
            await _dbContext.SaveChangesAsync();

            var request = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = item.Id, Quantity = 1 }
                },
                AmountTendered = 200.00m,
                IdempotencyKey = Guid.NewGuid().ToString()
            };

            var act = () => _counterBillingService.SubmitCounterBillAsync(request);
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("*unavailable*");
        }

        [Fact]
        public async Task SubmitCounterBill_ZeroOrNegativeQuantity_ThrowsDomainException()
        {
            var (_, _, item, _) = await SetupTestDataAsync();

            var request = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = item.Id, Quantity = 0 }
                },
                AmountTendered = 100.00m,
                IdempotencyKey = Guid.NewGuid().ToString()
            };

            var act = () => _counterBillingService.SubmitCounterBillAsync(request);
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("*greater than zero*");
        }

        [Fact]
        public async Task SubmitCounterBill_StockExceeded_ThrowsDomainException()
        {
            var (_, _, item, _) = await SetupTestDataAsync();
            item.StockQuantity = 3;
            await _dbContext.SaveChangesAsync();

            var request = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = item.Id, Quantity = 5 }
                },
                AmountTendered = 1000.00m,
                IdempotencyKey = Guid.NewGuid().ToString()
            };

            var act = () => _counterBillingService.SubmitCounterBillAsync(request);
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("*Not enough stock*");
        }

        [Fact]
        public async Task SubmitCounterBill_ConsidersActiveOnlineReservations_CannotConsumeReservedStock()
        {
            var (restaurant, _, item, _) = await SetupTestDataAsync();
            item.StockQuantity = 10;
            await _dbContext.SaveChangesAsync();

            // Online reservation holds 7 units
            await _dbContext.StockReservations.AddAsync(new StockReservation
            {
                MenuItemId = item.Id,
                Quantity = 7,
                OrderId = Guid.NewGuid(),
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5)
            });
            await _dbContext.SaveChangesAsync();

            // Available for counter is 10 - 7 = 3. Requesting 4 must fail!
            var request = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = item.Id, Quantity = 4 }
                },
                AmountTendered = 1000.00m,
                IdempotencyKey = Guid.NewGuid().ToString()
            };

            var act = () => _counterBillingService.SubmitCounterBillAsync(request);
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("*Only 3 available*");
        }

        [Fact]
        public async Task SubmitCounterBill_IdempotencyKey_SameDetailsReturnsExistingBill()
        {
            var (_, _, item, _) = await SetupTestDataAsync();
            var key = "UNIQUE-IDEMPOTENCY-KEY-123";

            var request = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = item.Id, Quantity = 1 }
                },
                AmountTendered = 200.00m,
                IdempotencyKey = key
            };

            var firstResponse = await _counterBillingService.SubmitCounterBillAsync(request);
            var secondResponse = await _counterBillingService.SubmitCounterBillAsync(request);

            secondResponse.OrderId.Should().Be(firstResponse.OrderId);
            secondResponse.OrderNumber.Should().Be(firstResponse.OrderNumber);
            secondResponse.Total.Should().Be(firstResponse.Total);

            // Item stock was only decremented once (from 20 to 19)
            var dbItem = await _dbContext.MenuItems.FindAsync(item.Id);
            dbItem!.StockQuantity.Should().Be(19);
        }

        [Fact]
        public async Task SubmitCounterBill_IdempotencyKey_DifferentDetailsThrowsDomainException()
        {
            var (_, _, item, _) = await SetupTestDataAsync();
            var key = "UNIQUE-IDEMPOTENCY-KEY-456";

            var request1 = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = item.Id, Quantity = 1 }
                },
                AmountTendered = 200.00m,
                IdempotencyKey = key
            };
            await _counterBillingService.SubmitCounterBillAsync(request1);

            // Second request with same key but different quantity (2 instead of 1)
            var request2 = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = item.Id, Quantity = 2 }
                },
                AmountTendered = 300.00m,
                IdempotencyKey = key
            };

            var act = () => _counterBillingService.SubmitCounterBillAsync(request2);
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("*already been used for an order with different details*");
        }

        [Fact]
        public async Task LegacyRestaurant_DoesNotAutomaticallyHaveCounterBilling()
        {
            var legacyRestaurantId = Guid.NewGuid();
            var legacyRestaurant = new Restaurant
            {
                Id = legacyRestaurantId,
                Name = "Old Diner",
                CreatedUtc = AppModules.LegacyCutoffUtc.AddDays(-10),
                IsActive = true
            };
            await _dbContext.Restaurants.AddAsync(legacyRestaurant);
            await _dbContext.SaveChangesAsync();

            // Legacy restaurant retains original 4 modules
            var hasDigitalMenu = await _entitlementService.HasModuleAsync(legacyRestaurantId, AppModules.DigitalMenu);
            var hasOnlineOrdering = await _entitlementService.HasModuleAsync(legacyRestaurantId, AppModules.OnlineOrdering);
            var hasCollectionScanner = await _entitlementService.HasModuleAsync(legacyRestaurantId, AppModules.CollectionScanner);
            var hasReports = await _entitlementService.HasModuleAsync(legacyRestaurantId, AppModules.Reports);

            hasDigitalMenu.Should().BeTrue();
            hasOnlineOrdering.Should().BeTrue();
            hasCollectionScanner.Should().BeTrue();
            hasReports.Should().BeTrue();

            // CounterBilling must NOT be automatically enabled
            var hasCounterBilling = await _entitlementService.HasModuleAsync(legacyRestaurantId, AppModules.CounterBilling);
            hasCounterBilling.Should().BeFalse();

            var enabledModules = await _entitlementService.GetEnabledModulesAsync(legacyRestaurantId);
            enabledModules.Should().NotContain(AppModules.CounterBilling);
        }

        [Fact]
        public async Task ExplicitlyProvisionedRestaurant_WithCounterBilling_HasAccess()
        {
            var restaurantId = Guid.NewGuid();
            var restaurant = new Restaurant
            {
                Id = restaurantId,
                Name = "Modern Bistro",
                CreatedUtc = DateTime.UtcNow,
                IsActive = true
            };
            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantModules.AddAsync(new RestaurantModule
            {
                RestaurantId = restaurantId,
                ModuleKey = AppModules.CounterBilling,
                IsEnabled = true
            });
            await _dbContext.SaveChangesAsync();

            var hasCounterBilling = await _entitlementService.HasModuleAsync(restaurantId, AppModules.CounterBilling);
            hasCounterBilling.Should().BeTrue();

            var enabledModules = await _entitlementService.GetEnabledModulesAsync(restaurantId);
            enabledModules.Should().Contain(AppModules.CounterBilling);
        }
    }
}

