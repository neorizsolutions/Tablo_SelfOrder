using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.DigitalMenu;
using Tablo.Application.Orders;
using Tablo.Application.PlatformAdmin;
using Tablo.Application.Services;
using Tablo.Domain.Common;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;
using Tablo.Infrastructure.Persistence;
using Tablo.Infrastructure.Services;
using Xunit;

namespace Tablo.UnitTests
{
    public class DigitalMenuUnitTests : IDisposable
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly FakeCurrentTenant _fakeTenant;
        private readonly FakeStorageService _fakeStorage;
        private readonly FakeAuditLogService _fakeAuditLogService;
        private readonly RestaurantEntitlementService _entitlementService;
        private readonly DigitalMenuService _digitalMenuService;
        private readonly OrderService _orderService;

        public DigitalMenuUnitTests()
        {
            _fakeTenant = new FakeCurrentTenant();
            _fakeStorage = new FakeStorageService();
            _fakeAuditLogService = new FakeAuditLogService();
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(x => x.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            _dbContext = new ApplicationDbContext(options, _fakeTenant, new FakeEncryptionService());
            _entitlementService = new RestaurantEntitlementService(_dbContext, _fakeAuditLogService);
            _digitalMenuService = new DigitalMenuService(_dbContext, _entitlementService, _fakeStorage);
            _orderService = new OrderService(_dbContext, _fakeTenant, new FakeInventoryNotifier(), _fakeStorage, _entitlementService);
        }

        public void Dispose()
        {
            _dbContext.Dispose();
        }

        private class FakeInventoryNotifier : IInventoryNotifier
        {
            public Task NotifyAvailabilityChangedAsync(Guid restaurantId, Guid menuItemId, int availableStock, IEnumerable<Tablo.Application.Common.Models.PendingReservation> pendingReservations)
            {
                return Task.CompletedTask;
            }
        }

        private class FakeStorageService : IStorageService
        {
            public Task<string> UploadFileAsync(System.IO.Stream fileStream, string fileName, string contentType, string prefix, CancellationToken cancellationToken = default) => Task.FromResult($"fake_url/{fileName}");
            public Task DeleteFileAsync(string fileUrl, CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiration, CancellationToken cancellationToken = default) => Task.FromResult(objectKey);
        }

        private class FakeAuditLogService : IAuditLogService
        {
            public Task RecordEventAsync(AuditAction action, Guid? restaurantId = null, string? reason = null, string? details = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task<Tablo.Application.Common.Models.PagedResponse<AuditLogResponse>> GetAuditLogsAsync(GetAuditLogsQuery query, CancellationToken cancellationToken = default)
                => Task.FromResult(new Tablo.Application.Common.Models.PagedResponse<AuditLogResponse>(new List<AuditLogResponse>(), 0, 1, 10));
        }

        [Fact]
        public async Task GetPublicDigitalMenuAsync_WithValidActiveRestaurant_ReturnsCompleteMenuHierarchy()
        {
            // Arrange
            var restaurantId = Guid.NewGuid();
            var qrToken = "digital-menu-token-123";

            var restaurant = new Restaurant
            {
                Id = restaurantId,
                Name = "Urban Bistro",
                Address = "123 Gourmet Street",
                Phone = "+91 9876543210",
                Logo = "https://cdn.example.com/logo.png",
                QrToken = qrToken,
                IsActive = true,
                AccessStatus = AccessStatus.Active
            };

            var settings = new RestaurantSettings
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                Currency = "INR",
                Timezone = "Asia/Kolkata",
                OrderingEnabled = true
            };

            // Enable DigitalMenu module
            var module = new RestaurantModule
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                ModuleKey = AppModules.DigitalMenu,
                IsEnabled = true
            };

            var category = new MenuCategory
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                Name = "Appetizers",
                Description = "Starters and small bites",
                DisplayOrder = 1,
                IsActive = true
            };

            var item1 = new MenuItem
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                MenuCategoryId = category.Id,
                Name = "Crispy Calamari",
                Description = "Tender squid with garlic dip",
                Price = 280m,
                Image = "https://cdn.example.com/calamari.jpg",
                IsAvailable = true,
                DisplayOrder = 1,
                IsActive = true
            };

            var item2 = new MenuItem
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                MenuCategoryId = category.Id,
                Name = "Garlic Truffle Fries",
                Description = "Crispy potatoes with truffle oil",
                Price = 190m,
                Image = null,
                IsAvailable = false, // sold out
                DisplayOrder = 2,
                IsActive = true
            };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.RestaurantModules.AddAsync(module);
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddRangeAsync(item1, item2);
            await _dbContext.SaveChangesAsync();

            // Act - public lookup does not require tenant context
            var result = await _digitalMenuService.GetPublicDigitalMenuAsync(qrToken);

            // Assert
            result.Should().NotBeNull();
            result.RestaurantId.Should().Be(restaurantId);
            result.RestaurantName.Should().Be("Urban Bistro");
            result.Address.Should().Be("123 Gourmet Street");
            result.Phone.Should().Be("+91 9876543210");
            result.LogoUrl.Should().Be("https://cdn.example.com/logo.png");
            result.Currency.Should().Be("INR");
            result.Categories.Should().HaveCount(1);

            var catResult = result.Categories.First();
            catResult.Name.Should().Be("Appetizers");
            catResult.Items.Should().HaveCount(2);

            var firstItem = catResult.Items.First(i => i.Name == "Crispy Calamari");
            firstItem.Price.Should().Be(280m);
            firstItem.IsAvailable.Should().BeTrue();
            firstItem.ImageUrl.Should().Be("https://cdn.example.com/calamari.jpg");

            var secondItem = catResult.Items.First(i => i.Name == "Garlic Truffle Fries");
            secondItem.Price.Should().Be(190m);
            secondItem.IsAvailable.Should().BeFalse();
        }

        [Fact]
        public async Task GetPublicDigitalMenuAsync_WhenRestaurantIsBlocked_ThrowsDomainException()
        {
            // Arrange
            var qrToken = "blocked-token";
            var restaurant = new Restaurant
            {
                Id = Guid.NewGuid(),
                Name = "Blocked Cafe",
                QrToken = qrToken,
                IsActive = true,
                AccessStatus = AccessStatus.Blocked
            };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.SaveChangesAsync();

            // Act & Assert
            var act = async () => await _digitalMenuService.GetPublicDigitalMenuAsync(qrToken);
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("*Menu Currently Unavailable*");
        }

        [Fact]
        public async Task GetPublicDigitalMenuAsync_WhenRestaurantIsInactive_ThrowsDomainException()
        {
            // Arrange
            var qrToken = "inactive-token";
            var restaurant = new Restaurant
            {
                Id = Guid.NewGuid(),
                Name = "Closed Bistro",
                QrToken = qrToken,
                IsActive = false,
                AccessStatus = AccessStatus.Active
            };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.SaveChangesAsync();

            // Act & Assert
            var act = async () => await _digitalMenuService.GetPublicDigitalMenuAsync(qrToken);
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("*currently closed*");
        }

        [Fact]
        public async Task GetPublicDigitalMenuAsync_WhenDigitalMenuModuleDisabled_ThrowsDomainException()
        {
            // Arrange
            var restaurantId = Guid.NewGuid();
            var qrToken = "token-no-digital-menu";
            var restaurant = new Restaurant
            {
                Id = restaurantId,
                Name = "Ordering Only Cafe",
                QrToken = qrToken,
                IsActive = true,
                AccessStatus = AccessStatus.Active
            };

            // Only OnlineOrdering is enabled, DigitalMenu is not enabled
            var module = new RestaurantModule
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                ModuleKey = AppModules.OnlineOrdering,
                IsEnabled = true
            };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantModules.AddAsync(module);
            await _dbContext.SaveChangesAsync();

            // Act & Assert
            var act = async () => await _digitalMenuService.GetPublicDigitalMenuAsync(qrToken);
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("*Digital menu is not available*");
        }

        [Fact]
        public async Task RestaurantEntitlementService_FallbackToAll_WhenLegacyRestaurantHasNoModuleRecords()
        {
            // Arrange - legacy restaurant created prior to cutoff with zero RestaurantModule rows
            var restaurantId = Guid.NewGuid();
            var restaurant = new Restaurant
            {
                Id = restaurantId,
                Name = "Legacy Restaurant",
                IsActive = true,
                CreatedUtc = AppModules.LegacyCutoffUtc.AddDays(-5)
            };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.SaveChangesAsync();

            // Act
            var canAccessDigitalMenu = await _entitlementService.HasModuleAsync(restaurantId, AppModules.DigitalMenu);
            var canAccessOrdering = await _entitlementService.HasModuleAsync(restaurantId, AppModules.OnlineOrdering);
            var canAccessScanner = await _entitlementService.HasModuleAsync(restaurantId, AppModules.CollectionScanner);
            var canAccessReports = await _entitlementService.HasModuleAsync(restaurantId, AppModules.Reports);
            var enabledModules = await _entitlementService.GetEnabledModulesAsync(restaurantId);

            // Assert - fail-safe guarantees zero regression for legacy restaurants
            canAccessDigitalMenu.Should().BeTrue();
            canAccessOrdering.Should().BeTrue();
            canAccessScanner.Should().BeTrue();
            canAccessReports.Should().BeTrue();
            enabledModules.Should().BeEquivalentTo(AppModules.LegacyDefaultModules);
        }

        [Fact]
        public async Task RestaurantEntitlementService_DeniesAccess_WhenModernRestaurantHasMissingOrDeletedRecords()
        {
            // Arrange - modern restaurant created after cutoff with zero RestaurantModule rows (e.g. records deleted)
            var restaurantId = Guid.NewGuid();
            var restaurant = new Restaurant
            {
                Id = restaurantId,
                Name = "Modern Restaurant With Deleted Records",
                IsActive = true,
                CreatedUtc = AppModules.LegacyCutoffUtc.AddDays(5) // Created after cutoff
            };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.SaveChangesAsync();

            // Act
            var canAccessDigitalMenu = await _entitlementService.HasModuleAsync(restaurantId, AppModules.DigitalMenu);
            var canAccessOrdering = await _entitlementService.HasModuleAsync(restaurantId, AppModules.OnlineOrdering);
            var enabledModules = await _entitlementService.GetEnabledModulesAsync(restaurantId);

            // Assert - deleting records strictly denies access; never accidentally grants all modules
            canAccessDigitalMenu.Should().BeFalse();
            canAccessOrdering.Should().BeFalse();
            enabledModules.Should().BeEmpty();
        }

        [Fact]
        public async Task RestaurantEntitlementService_EnforcesStrictEntitlements_WhenModulesAreProvisioned()
        {
            // Arrange - restaurant has only DigitalMenu provisioned
            var restaurantId = Guid.NewGuid();
            var restaurant = new Restaurant
            {
                Id = restaurantId,
                Name = "Menu Only Cafe",
                IsActive = true
            };

            var module = new RestaurantModule
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                ModuleKey = AppModules.DigitalMenu,
                IsEnabled = true
            };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantModules.AddAsync(module);
            await _dbContext.SaveChangesAsync();

            // Act & Assert
            (await _entitlementService.HasModuleAsync(restaurantId, AppModules.DigitalMenu)).Should().BeTrue();
            (await _entitlementService.HasModuleAsync(restaurantId, AppModules.OnlineOrdering)).Should().BeFalse();
            (await _entitlementService.HasModuleAsync(restaurantId, AppModules.CollectionScanner)).Should().BeFalse();
            (await _entitlementService.HasModuleAsync(restaurantId, AppModules.Reports)).Should().BeFalse();
        }

        [Fact]
        public async Task RestaurantEntitlementService_ScannerDependency_RequiresOnlineOrderingToBeEnabled()
        {
            // Arrange: Restaurant has CollectionScanner enabled, but NOT OnlineOrdering
            var restaurantId = Guid.NewGuid();
            var restaurant = new Restaurant
            {
                Id = restaurantId,
                Name = "Scanner Only Attempt",
                IsActive = true
            };

            var scannerModule = new RestaurantModule
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                ModuleKey = AppModules.CollectionScanner,
                IsEnabled = true
            };

            var orderingModule = new RestaurantModule
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                ModuleKey = AppModules.OnlineOrdering,
                IsEnabled = false // Ordering explicitly disabled
            };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantModules.AddRangeAsync(scannerModule, orderingModule);
            await _dbContext.SaveChangesAsync();

            // Act & Assert: HasModuleAsync for CollectionScanner must be false
            var canAccessScanner = await _entitlementService.HasModuleAsync(restaurantId, AppModules.CollectionScanner);
            canAccessScanner.Should().BeFalse();

            var enabledModules = await _entitlementService.GetEnabledModulesAsync(restaurantId);
            enabledModules.Should().NotContain(AppModules.CollectionScanner);

            // Now enable OnlineOrdering:
            orderingModule.IsEnabled = true;
            await _dbContext.SaveChangesAsync();

            var canAccessScannerAfter = await _entitlementService.HasModuleAsync(restaurantId, AppModules.CollectionScanner);
            canAccessScannerAfter.Should().BeTrue();
        }

        [Fact]
        public async Task SetRestaurantModulesAsync_NeverDeletesRecords_SetsDisabledModulesExplicitly()
        {
            // Arrange
            var restaurantId = Guid.NewGuid();
            var restaurant = new Restaurant
            {
                Id = restaurantId,
                Name = "Configured Restaurant",
                IsActive = true
            };
            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.SaveChangesAsync();

            // Act: Configure restaurant with only DigitalMenu
            await _entitlementService.SetRestaurantModulesAsync(restaurantId, new[] { AppModules.DigitalMenu });

            // Assert: All 4 modules exist in DB, but only DigitalMenu is IsEnabled = true
            var records = await _dbContext.RestaurantModules.Where(m => m.RestaurantId == restaurantId).ToListAsync();
            records.Should().HaveCount(AppModules.All.Count);

            var digitalMenuRecord = records.First(r => r.ModuleKey == AppModules.DigitalMenu);
            digitalMenuRecord.IsEnabled.Should().BeTrue();

            var orderingRecord = records.First(r => r.ModuleKey == AppModules.OnlineOrdering);
            orderingRecord.IsEnabled.Should().BeFalse();

            // Act 2: Disable ALL modules (empty list)
            await _entitlementService.SetRestaurantModulesAsync(restaurantId, Array.Empty<string>());

            var recordsAfterClear = await _dbContext.RestaurantModules.Where(m => m.RestaurantId == restaurantId).ToListAsync();
            recordsAfterClear.Should().HaveCount(AppModules.All.Count);
            recordsAfterClear.Should().OnlyContain(m => m.IsEnabled == false);

            // Crucial: HasModuleAsync must be false for all modules (not fall back to all!)
            (await _entitlementService.HasModuleAsync(restaurantId, AppModules.DigitalMenu)).Should().BeFalse();
            (await _entitlementService.HasModuleAsync(restaurantId, AppModules.OnlineOrdering)).Should().BeFalse();
        }

        [Fact]
        public async Task OrderService_CreatePublicOrderAsync_WhenOnlineOrderingDisabled_ThrowsDomainException()
        {
            // Arrange
            var restaurantId = Guid.NewGuid();
            var qrToken = "menu-only-token";
            var restaurant = new Restaurant
            {
                Id = restaurantId,
                Name = "Digital Menu Exclusive Restaurant",
                QrToken = qrToken,
                IsActive = true,
                AccessStatus = AccessStatus.Active
            };

            var settings = new RestaurantSettings
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                OrderingEnabled = true
            };

            // Only DigitalMenu module enabled
            var module = new RestaurantModule
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                ModuleKey = AppModules.DigitalMenu,
                IsEnabled = true
            };

            var category = new MenuCategory
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                Name = "Drinks",
                IsActive = true
            };

            var item = new MenuItem
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                MenuCategoryId = category.Id,
                Name = "Iced Latte",
                Price = 150m,
                IsAvailable = true,
                IsActive = true
            };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.RestaurantModules.AddAsync(module);
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            var orderRequest = new CreatePublicOrderRequest(
                QrToken: qrToken,
                Items: new[] { new CreateOrderItemRequest(item.Id, 1) }
            );

            // Act & Assert - direct API order attempt should be blocked at OrderService level
            var act = async () => await _orderService.CreatePublicOrderAsync(orderRequest);
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("*Online ordering is not enabled*");
        }

        [Fact]
        public async Task DigitalMenu_EnforcesTenantIsolation_NeverReturnsItemsFromOtherRestaurants()
        {
            // Arrange
            var restaurantAId = Guid.NewGuid();
            var restaurantBId = Guid.NewGuid();
            var qrTokenA = "token-restaurant-a";

            var restaurantA = new Restaurant { Id = restaurantAId, Name = "Restaurant A", QrToken = qrTokenA, IsActive = true };
            var restaurantB = new Restaurant { Id = restaurantBId, Name = "Restaurant B", QrToken = "token-b", IsActive = true };

            var moduleA = new RestaurantModule { Id = Guid.NewGuid(), RestaurantId = restaurantAId, ModuleKey = AppModules.DigitalMenu, IsEnabled = true };
            var moduleB = new RestaurantModule { Id = Guid.NewGuid(), RestaurantId = restaurantBId, ModuleKey = AppModules.DigitalMenu, IsEnabled = true };
            await _dbContext.RestaurantModules.AddRangeAsync(moduleA, moduleB);

            var catA = new MenuCategory { Id = Guid.NewGuid(), RestaurantId = restaurantAId, Name = "Cat A", IsActive = true };
            var itemA = new MenuItem { Id = Guid.NewGuid(), RestaurantId = restaurantAId, MenuCategoryId = catA.Id, Name = "Item A", Price = 100m, IsAvailable = true, IsActive = true };

            var catB = new MenuCategory { Id = Guid.NewGuid(), RestaurantId = restaurantBId, Name = "Cat B", IsActive = true };
            var itemB = new MenuItem { Id = Guid.NewGuid(), RestaurantId = restaurantBId, MenuCategoryId = catB.Id, Name = "Secret Recipe Item B", Price = 500m, IsAvailable = true, IsActive = true };

            await _dbContext.Restaurants.AddRangeAsync(restaurantA, restaurantB);
            await _dbContext.MenuCategories.AddRangeAsync(catA, catB);
            await _dbContext.MenuItems.AddRangeAsync(itemA, itemB);
            await _dbContext.SaveChangesAsync();

            // Act
            var result = await _digitalMenuService.GetPublicDigitalMenuAsync(qrTokenA);

            // Assert
            result.RestaurantName.Should().Be("Restaurant A");
            result.Categories.Should().ContainSingle(c => c.Name == "Cat A");
            result.Categories.Should().NotContain(c => c.Name == "Cat B");

            var allItems = result.Categories.SelectMany(c => c.Items).ToList();
            allItems.Should().ContainSingle(i => i.Name == "Item A");
            allItems.Should().NotContain(i => i.Name == "Secret Recipe Item B");
        }
    }
}
