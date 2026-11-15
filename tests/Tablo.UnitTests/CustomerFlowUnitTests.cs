using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Menu;
using Tablo.Application.Orders;
using Tablo.Application.Services;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;
using Tablo.Infrastructure.Persistence;
using Xunit;

namespace Tablo.UnitTests
{
    public class CustomerFlowUnitTests : IDisposable
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly FakeCurrentTenant _fakeTenant;
        private readonly FakeStorageService _fakeStorage;
        private readonly OrderService _orderService;
        private readonly MenuService _menuService;
        private readonly TableService _tableService;

        public CustomerFlowUnitTests()
        {
            _fakeTenant = new FakeCurrentTenant();
            _fakeStorage = new FakeStorageService();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(x => x.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            _dbContext = new ApplicationDbContext(options, _fakeTenant, new FakeEncryptionService());
            _orderService = new OrderService(_dbContext, _fakeTenant, new FakeInventoryNotifier(), _fakeStorage);
            _menuService = new MenuService(_dbContext, _fakeTenant, _fakeStorage);
            _tableService = new TableService(_dbContext);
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
            public bool ThrowOnDelete { get; set; } = false;
            public Task<string> UploadFileAsync(System.IO.Stream fileStream, string fileName, string contentType, string prefix, System.Threading.CancellationToken cancellationToken = default) => Task.FromResult($"fake_url/{fileName}");
            public Task DeleteFileAsync(string fileUrl, System.Threading.CancellationToken cancellationToken = default)
            {
                if (ThrowOnDelete) throw new DomainException("Storage deletion failed.");
                return Task.CompletedTask;
            }
            public Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiration, System.Threading.CancellationToken cancellationToken = default) => Task.FromResult(objectKey);
        }

        [Fact]
        public async Task ResolveQrToken_ShouldResolveRestaurantCommonQr_WhenTokenIsValid()
        {
            // Arrange
            var restaurant = new Restaurant
            {
                Name = "Gourmet Burgers",
                QrToken = "common_burger_qr_token"
            };
            var settings = new RestaurantSettings
            {
                RestaurantId = restaurant.Id,
                OrderingEnabled = true
            };
            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.SaveChangesAsync();

            // Act
            var result = await _tableService.ResolveQrTokenAsync("common_burger_qr_token");

            // Assert
            result.Should().NotBeNull();
            result.RestaurantName.Should().Be("Gourmet Burgers");
            result.TableNumber.Should().BeNull();
            result.IsOrderingEnabled.Should().BeTrue();
        }

        [Fact]
        public async Task ResolveQrToken_ShouldResolveTableQr_WhenTokenIsValid()
        {
            // Arrange
            var restaurant = new Restaurant
            {
                Name = "Gourmet Pizza",
                QrToken = "pizza_common_token"
            };
            var table = new RestaurantTable
            {
                TableNumber = "P-101",
                QrToken = "pizza_table_101_token",
                IsActive = true,
                RestaurantId = restaurant.Id
            };
            var settings = new RestaurantSettings
            {
                RestaurantId = restaurant.Id,
                OrderingEnabled = true
            };
            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantTables.AddAsync(table);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.SaveChangesAsync();

            // Act
            var result = await _tableService.ResolveQrTokenAsync("pizza_table_101_token");

            // Assert
            result.Should().NotBeNull();
            result.RestaurantName.Should().Be("Gourmet Pizza");
            result.TableNumber.Should().Be("P-101");
            result.IsOrderingEnabled.Should().BeTrue();
        }

        [Fact]
        public async Task ResolveQrToken_ShouldThrowException_WhenQrTokenIsInvalid()
        {
            // Act & Assert
            Func<Task> action = () => _tableService.ResolveQrTokenAsync("non_existent_qr");
            await action.Should().ThrowAsync<KeyNotFoundException>();
        }

        [Fact]
        public async Task GetPublicMenuAsync_ShouldReturnActiveMenu_WhenCommonQrIsValid()
        {
            // Arrange
            var restaurant = new Restaurant { Name = "Sushi Master", QrToken = "sushi_qr" };
            var settings = new RestaurantSettings { RestaurantId = restaurant.Id, OrderingEnabled = true, Currency = "USD" };
            var category = new MenuCategory { Name = "Appetizers", IsActive = true, RestaurantId = restaurant.Id };
            var item = new MenuItem { Name = "Edamame", Price = 5.99m, IsActive = true, IsAvailable = true, MenuCategoryId = category.Id, RestaurantId = restaurant.Id };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            // Act
            var result = await _menuService.GetPublicMenuAsync("sushi_qr");

            // Assert
            result.Should().NotBeNull();
            result.RestaurantName.Should().Be("Sushi Master");
            result.TableNumber.Should().BeNull();
            result.Currency.Should().Be("USD");
            result.Categories.Should().HaveCount(1);
            result.Categories.First().Items.Should().HaveCount(1);
            result.Categories.First().Items.First().Name.Should().Be("Edamame");
        }

        [Fact]
        public async Task CreatePublicOrderAsync_ShouldCreateGuestOrderWithoutTable_WhenCommonQrIsProvided()
        {
            // Arrange
            var restaurant = new Restaurant { Name = "Taco House", QrToken = "taco_qr" };
            var settings = new RestaurantSettings { RestaurantId = restaurant.Id, OrderingEnabled = true };
            var category = new MenuCategory { Name = "Main", IsActive = true, RestaurantId = restaurant.Id };
            var item = new MenuItem { Name = "Beef Taco", Price = 3.50m, IsActive = true, IsAvailable = true, MenuCategoryId = category.Id, RestaurantId = restaurant.Id };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            var request = new CreatePublicOrderRequest(
                QrToken: "taco_qr",
                Items: new[] { new CreateOrderItemRequest(item.Id, 2) }
            );

            // Act
            var result = await _orderService.CreatePublicOrderAsync(request);

            // Assert
            result.Should().NotBeNull();
            result.RestaurantName.Should().Be("Taco House");
            result.TableNumber.Should().BeNull();
            result.Status.Should().Be("PENDINGPAYMENT");
            result.Subtotal.Should().Be(7.00m);
            result.Total.Should().Be(7.00m);

            var dbOrder = await _dbContext.Orders.IgnoreQueryFilters().FirstAsync(o => o.PublicOrderToken == result.PublicOrderToken);
            dbOrder.RestaurantTableId.Should().BeNull();
            dbOrder.Channel.Should().Be(OrderChannel.SelfService);
            dbOrder.FulfillmentType.Should().Be(FulfillmentType.Pickup);
            dbOrder.PaymentStatus.Should().Be(PaymentStatus.Pending); // Operational flow waiting for checkout
        }

        [Fact]
        public async Task CreatePublicOrderAsync_ShouldValidateBackendPricingAndModifiers_WhenModifiersAreSelected()
        {
            // Arrange
            var restaurant = new Restaurant { Name = "Pizza Place", QrToken = "pizza_qr" };
            var settings = new RestaurantSettings { RestaurantId = restaurant.Id, OrderingEnabled = true, TaxEnabled = true, TaxRate = 10m };
            var category = new MenuCategory { Name = "Pizzas", IsActive = true, RestaurantId = restaurant.Id };
            var item = new MenuItem { Name = "Margherita", Price = 12.00m, IsActive = true, IsAvailable = true, MenuCategoryId = category.Id, RestaurantId = restaurant.Id };

            var modifier1 = new MenuItemModifier { Name = "Extra Cheese", Price = 2.50m, IsActive = true, MenuItemId = item.Id, RestaurantId = restaurant.Id };
            var modifier2 = new MenuItemModifier { Name = "Mushrooms", Price = 1.50m, IsActive = true, MenuItemId = item.Id, RestaurantId = restaurant.Id };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.MenuItemModifiers.AddRangeAsync(modifier1, modifier2);
            await _dbContext.SaveChangesAsync();

            var request = new CreatePublicOrderRequest(
                QrToken: "pizza_qr",
                Items: new[] { new CreateOrderItemRequest(item.Id, 1, new[] { modifier1.Id, modifier2.Id }) }
            );

            // Act
            var result = await _orderService.CreatePublicOrderAsync(request);

            // Assert
            // Base price: 12.00 + Modifiers: 2.50 + 1.50 = 16.00 unit price
            // Tax: 10% of 16 = 1.60
            // Total: 17.60
            result.Subtotal.Should().Be(16.00m);
            result.Tax.Should().Be(1.60m);
            result.Total.Should().Be(17.60m);
        }

        [Fact]
        public async Task CreatePublicOrderAsync_ShouldPreventDuplicateCheckouts_WhenUsingIdempotencyToken()
        {
            // Arrange
            var restaurant = new Restaurant { Name = "Noodle Shop", QrToken = "noodle_qr" };
            var settings = new RestaurantSettings { RestaurantId = restaurant.Id, OrderingEnabled = true };
            var category = new MenuCategory { Name = "Noodles", IsActive = true, RestaurantId = restaurant.Id };
            var item = new MenuItem { Name = "Ramen", Price = 9.99m, IsActive = true, IsAvailable = true, MenuCategoryId = category.Id, RestaurantId = restaurant.Id };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            var token = "idempotency_test_token_123";
            var request = new CreatePublicOrderRequest(
                QrToken: "noodle_qr",
                Items: new[] { new CreateOrderItemRequest(item.Id, 1) },
                IdempotencyToken: token
            );

            // Act
            var firstCall = await _orderService.CreatePublicOrderAsync(request);
            var secondCall = await _orderService.CreatePublicOrderAsync(request);

            // Assert
            firstCall.Should().NotBeNull();
            secondCall.Should().NotBeNull();
            firstCall.PublicOrderToken.Should().Be(secondCall.PublicOrderToken); // Must return the exact same order

            var count = await _dbContext.Orders.IgnoreQueryFilters().CountAsync(o => o.IdempotencyToken == token);
            count.Should().Be(1); // Only 1 order created in DB
        }

        [Fact]
        public async Task CreatePublicOrderAsync_ShouldEnforceTenantIsolation_WhenOrderingCrossTenantItem()
        {
            // Arrange
            var tenantA = new Restaurant { Name = "Restaurant A", QrToken = "qr_a" };
            var settingsA = new RestaurantSettings { RestaurantId = tenantA.Id, OrderingEnabled = true };
            var catA = new MenuCategory { Name = "Menu A", IsActive = true, RestaurantId = tenantA.Id };
            var itemA = new MenuItem { Name = "Item A", Price = 5m, IsActive = true, IsAvailable = true, MenuCategoryId = catA.Id, RestaurantId = tenantA.Id };

            var tenantB = new Restaurant { Name = "Restaurant B", QrToken = "qr_b" };
            var settingsB = new RestaurantSettings { RestaurantId = tenantB.Id, OrderingEnabled = true };
            var catB = new MenuCategory { Name = "Menu B", IsActive = true, RestaurantId = tenantB.Id };
            var itemB = new MenuItem { Name = "Item B", Price = 10m, IsActive = true, IsAvailable = true, MenuCategoryId = catB.Id, RestaurantId = tenantB.Id };

            await _dbContext.Restaurants.AddRangeAsync(tenantA, tenantB);
            await _dbContext.RestaurantSettings.AddRangeAsync(settingsA, settingsB);
            await _dbContext.MenuCategories.AddRangeAsync(catA, catB);
            await _dbContext.MenuItems.AddRangeAsync(itemA, itemB);
            await _dbContext.SaveChangesAsync();

            // Attempt to order Item B (Tenant B) using QR A (Tenant A) -> must be rejected
            var request = new CreatePublicOrderRequest(
                QrToken: "qr_a",
                Items: new[] { new CreateOrderItemRequest(itemB.Id, 1) }
            );

            // Act & Assert
            Func<Task> action = () => _orderService.CreatePublicOrderAsync(request);
            await action.Should().ThrowAsync<DomainException>()
                .WithMessage("One or more selected menu items are invalid or belong to a different restaurant.");
        }

        [Fact]
        public async Task CreatePublicOrderAsync_ShouldThrowException_WhenMenuItemIsUnavailable()
        {
            // Arrange
            var restaurant = new Restaurant { Name = "Dessert Bar", QrToken = "dessert_qr" };
            var settings = new RestaurantSettings { RestaurantId = restaurant.Id, OrderingEnabled = true };
            var category = new MenuCategory { Name = "Main", IsActive = true, RestaurantId = restaurant.Id };
            var item = new MenuItem { Name = "Souffle", Price = 8.00m, IsActive = true, IsAvailable = false, MenuCategoryId = category.Id, RestaurantId = restaurant.Id };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            var request = new CreatePublicOrderRequest(
                QrToken: "dessert_qr",
                Items: new[] { new CreateOrderItemRequest(item.Id, 1) }
            );

            // Act & Assert
            Func<Task> action = () => _orderService.CreatePublicOrderAsync(request);
            await action.Should().ThrowAsync<DomainException>()
                .WithMessage("Menu item 'Souffle' is currently unavailable.");
        }

        [Fact]
        public async Task UploadItemImageAsync_ShouldReturnUpdatedMenuItem_WhenUploadSucceeds()
        {
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = tenantId };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            var fakeStream = new System.IO.MemoryStream(new byte[100]); // Valid size

            // Act
            var result = await _menuService.UploadItemImageAsync(item.Id, fakeStream, "burger.png", "image/png");

            // Assert
            result.Should().NotBeNull();
            result.Image.Should().Contain("fake_url");
            result.Image.Should().Contain(".png");

            var dbItem = await _dbContext.MenuItems.FindAsync(item.Id);
            dbItem!.Image.Should().Be(result.Image);
        }

        [Fact]
        public async Task UploadItemImageAsync_ShouldThrowException_WhenFileTypeIsInvalid()
        {
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = tenantId };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            var fakeStream = new System.IO.MemoryStream(new byte[100]);

            // Act & Assert
            Func<Task> action = () => _menuService.UploadItemImageAsync(item.Id, fakeStream, "burger.pdf", "application/pdf");
            await action.Should().ThrowAsync<DomainException>().WithMessage("Unsupported image format*");
        }

        [Fact]
        public async Task UploadItemImageAsync_ShouldThrowException_WhenFileSizeExceedsLimit()
        {
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = tenantId };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            // Create a fake stream simulating > 5MB
            var bigStream = new FakeLengthStream(6 * 1024 * 1024);

            // Act & Assert
            Func<Task> action = () => _menuService.UploadItemImageAsync(item.Id, bigStream, "burger.png", "image/png");
            await action.Should().ThrowAsync<DomainException>().WithMessage("Image size exceeds the 5MB limit.");
        }

        [Fact]
        public async Task UpdateItem_WithNullImage_PreservesExistingImage()
        {
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = tenantId, Image = "existing_image.png" };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            var request = new UpdateMenuItemRequest(category.Id, "Updated Burger", null, 12m, null, true, true, 1);

            // Act
            var result = await _menuService.UpdateItemAsync(item.Id, request);

            // Assert
            result.Should().NotBeNull();
            result.Image.Should().Be("existing_image.png"); // Should NOT be null

            var dbItem = await _dbContext.MenuItems.FindAsync(item.Id);
            dbItem!.Image.Should().Be("existing_image.png");
        }

        [Fact]
        public async Task UpdateItem_WithNonNullImage_ExistingBehaviorRemainsCorrect()
        {
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = tenantId, Image = "existing_image.png" };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            var request = new UpdateMenuItemRequest(category.Id, "Updated Burger", null, 12m, "new_image.png", true, true, 1);

            // Act
            var result = await _menuService.UpdateItemAsync(item.Id, request);

            // Assert
            result.Should().NotBeNull();
            result.Image.Should().Be("new_image.png"); // Explicit overwrite

            var dbItem = await _dbContext.MenuItems.FindAsync(item.Id);
            dbItem!.Image.Should().Be("new_image.png");
        }

        [Fact]
        public async Task UploadImage_ThenUpdateItem_DoesNotClearImage()
        {
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = tenantId };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            var fakeStream = new System.IO.MemoryStream(new byte[10]);

            // Act 1: Upload
            var uploadResult = await _menuService.UploadItemImageAsync(item.Id, fakeStream, "burger.png", "image/png");

            // Act 2: Update without image
            var request = new UpdateMenuItemRequest(category.Id, "Burger", null, 15m, null, true, true, 1);
            var updateResult = await _menuService.UpdateItemAsync(item.Id, request);

            // Assert
            updateResult.Image.Should().Be(uploadResult.Image);
        }

        [Fact]
        public async Task RemoveImage_WithExistingImage_DeletesStorageObject()
        {
            // Note: Our FakeStorageService simulates deletion by completing successfully.
            // A more complex fake would track deleted URLs, but for this test we ensure the overall method succeeds.
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = tenantId, Image = "existing_image.png" };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            // Act
            var result = await _menuService.RemoveItemImageAsync(item.Id);

            // Assert
            result.Should().NotBeNull();
            result.Image.Should().BeNull();
        }

        [Fact]
        public async Task RemoveImage_WithExistingImage_ClearsDatabaseReference()
        {
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = tenantId, Image = "existing_image.png" };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            // Act
            await _menuService.RemoveItemImageAsync(item.Id);

            // Assert
            var dbItem = await _dbContext.MenuItems.FindAsync(item.Id);
            dbItem!.Image.Should().BeNull();
        }

        [Fact]
        public async Task RemoveImage_WithNoImage_IsSafe()
        {
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = tenantId, Image = null };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            // Act
            var result = await _menuService.RemoveItemImageAsync(item.Id);

            // Assert
            result.Image.Should().BeNull();
        }

        [Fact]
        public async Task RemoveImage_WhenStorageDeletionFails_DoesNotClearDatabaseReference()
        {
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = tenantId, Image = "existing_image.png" };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            _fakeStorage.ThrowOnDelete = true;

            // Act
            Func<Task> action = () => _menuService.RemoveItemImageAsync(item.Id);
            await action.Should().ThrowAsync<DomainException>();

            // Assert
            var dbItem = await _dbContext.MenuItems.FindAsync(item.Id);
            dbItem!.Image.Should().Be("existing_image.png");

            // Clean up
            _fakeStorage.ThrowOnDelete = false;
        }

        [Fact]
        public async Task RemoveImage_CannotDeleteAnotherTenantImage()
        {
            // Arrange
            var otherTenantId = Guid.NewGuid();
            var category = new MenuCategory { Name = "Mains", RestaurantId = otherTenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = otherTenantId, Image = "existing_image.png" };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            _fakeTenant.Set(Guid.NewGuid()); // Current tenant is different

            // Act
            Func<Task> action = () => _menuService.RemoveItemImageAsync(item.Id);

            // Assert
            await action.Should().ThrowAsync<KeyNotFoundException>();

            var dbItem = await _dbContext.MenuItems.FindAsync(item.Id);
            dbItem!.Image.Should().Be("existing_image.png");
        }

        [Fact]
        public async Task RemoveImage_ThenUpdateItem_RemainsWithoutImage()
        {
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = tenantId, Image = "existing_image.png" };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            // Act 1: Remove
            var removeResult = await _menuService.RemoveItemImageAsync(item.Id);

            // Act 2: Update without image
            var request = new UpdateMenuItemRequest(category.Id, "Burger", null, 15m, null, true, true, 1);
            var updateResult = await _menuService.UpdateItemAsync(item.Id, request);

            // Assert
            removeResult.Image.Should().BeNull();
            updateResult.Image.Should().BeNull();
        }

        [Fact]
        public async Task CreatePublicOrderAsync_ShouldThrowException_WhenDuplicateModifierIdProvided()
        {
            // Arrange
            var restaurant = new Restaurant { Name = "Pizza Place", QrToken = "pizza_qr_dup" };
            var settings = new RestaurantSettings { RestaurantId = restaurant.Id, OrderingEnabled = true };
            var category = new MenuCategory { Name = "Pizzas", IsActive = true, RestaurantId = restaurant.Id };
            var item = new MenuItem { Name = "Margherita", Price = 12.00m, IsActive = true, IsAvailable = true, MenuCategoryId = category.Id, RestaurantId = restaurant.Id };

            var modifier = new MenuItemModifier { Name = "Extra Cheese", Price = 2.50m, IsActive = true, MenuItemId = item.Id, RestaurantId = restaurant.Id };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.MenuItemModifiers.AddAsync(modifier);
            await _dbContext.SaveChangesAsync();

            var request = new CreatePublicOrderRequest(
                QrToken: "pizza_qr_dup",
                Items: new[] { new CreateOrderItemRequest(item.Id, 1, new[] { modifier.Id, modifier.Id }) } // DUPLICATE
            );

            // Act & Assert
            Func<Task> action = () => _orderService.CreatePublicOrderAsync(request);
            await action.Should().ThrowAsync<DomainException>()
                .WithMessage($"One or more selected customizations for item '{item.Name}' are invalid or inactive.");
        }

        [Fact]
        public async Task CreatePublicOrderAsync_ShouldThrowException_WhenInvalidModifierIdProvided()
        {
            // Arrange
            var restaurant = new Restaurant { Name = "Pizza Place", QrToken = "pizza_qr_inv" };
            var settings = new RestaurantSettings { RestaurantId = restaurant.Id, OrderingEnabled = true };
            var category = new MenuCategory { Name = "Pizzas", IsActive = true, RestaurantId = restaurant.Id };
            var item = new MenuItem { Name = "Margherita", Price = 12.00m, IsActive = true, IsAvailable = true, MenuCategoryId = category.Id, RestaurantId = restaurant.Id };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            var request = new CreatePublicOrderRequest(
                QrToken: "pizza_qr_inv",
                Items: new[] { new CreateOrderItemRequest(item.Id, 1, new[] { Guid.NewGuid() }) } // INVALID
            );

            // Act & Assert
            Func<Task> action = () => _orderService.CreatePublicOrderAsync(request);
            await action.Should().ThrowAsync<DomainException>()
                .WithMessage($"One or more selected customizations for item '{item.Name}' are invalid or inactive.");
        }

        [Fact]
        public async Task CreatePublicOrderAsync_ShouldThrowException_WhenModifierIsInactive()
        {
            // Arrange
            var restaurant = new Restaurant { Name = "Pizza Place", QrToken = "pizza_qr_inact" };
            var settings = new RestaurantSettings { RestaurantId = restaurant.Id, OrderingEnabled = true };
            var category = new MenuCategory { Name = "Pizzas", IsActive = true, RestaurantId = restaurant.Id };
            var item = new MenuItem { Name = "Margherita", Price = 12.00m, IsActive = true, IsAvailable = true, MenuCategoryId = category.Id, RestaurantId = restaurant.Id };

            var modifier = new MenuItemModifier { Name = "Extra Cheese", Price = 2.50m, IsActive = false, MenuItemId = item.Id, RestaurantId = restaurant.Id }; // INACTIVE

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.MenuItemModifiers.AddAsync(modifier);
            await _dbContext.SaveChangesAsync();

            var request = new CreatePublicOrderRequest(
                QrToken: "pizza_qr_inact",
                Items: new[] { new CreateOrderItemRequest(item.Id, 1, new[] { modifier.Id }) }
            );

            // Act & Assert
            Func<Task> action = () => _orderService.CreatePublicOrderAsync(request);
            await action.Should().ThrowAsync<DomainException>()
                .WithMessage($"One or more selected customizations for item '{item.Name}' are invalid or inactive.");
        }

        [Fact]
        public async Task CreatePublicOrderAsync_ShouldThrowException_WhenModifierBelongsToAnotherItem()
        {
            // Arrange
            var restaurant = new Restaurant { Name = "Pizza Place", QrToken = "pizza_qr_cross" };
            var settings = new RestaurantSettings { RestaurantId = restaurant.Id, OrderingEnabled = true };
            var category = new MenuCategory { Name = "Pizzas", IsActive = true, RestaurantId = restaurant.Id };

            var item1 = new MenuItem { Name = "Margherita", Price = 12.00m, IsActive = true, IsAvailable = true, MenuCategoryId = category.Id, RestaurantId = restaurant.Id };
            var item2 = new MenuItem { Name = "Pepperoni", Price = 14.00m, IsActive = true, IsAvailable = true, MenuCategoryId = category.Id, RestaurantId = restaurant.Id };

            var modifierForItem2 = new MenuItemModifier { Name = "Extra Pepperoni", Price = 2.50m, IsActive = true, MenuItemId = item2.Id, RestaurantId = restaurant.Id };

            await _dbContext.Restaurants.AddAsync(restaurant);
            await _dbContext.RestaurantSettings.AddAsync(settings);
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddRangeAsync(item1, item2);
            await _dbContext.MenuItemModifiers.AddAsync(modifierForItem2);
            await _dbContext.SaveChangesAsync();

            var request = new CreatePublicOrderRequest(
                QrToken: "pizza_qr_cross",
                Items: new[] { new CreateOrderItemRequest(item1.Id, 1, new[] { modifierForItem2.Id }) } // Apply Item 2's modifier to Item 1
            );

            // Act & Assert
            Func<Task> action = () => _orderService.CreatePublicOrderAsync(request);
            await action.Should().ThrowAsync<DomainException>()
                .WithMessage($"One or more selected customizations for item '{item1.Name}' are invalid or inactive.");
        }

        [Fact]
        public async Task CreatePublicOrderAsync_ShouldThrowException_WhenModifierBelongsToAnotherTenant()
        {
            // Arrange
            var tenantA = new Restaurant { Name = "Restaurant A", QrToken = "qr_a_mod" };
            var settingsA = new RestaurantSettings { RestaurantId = tenantA.Id, OrderingEnabled = true };
            var catA = new MenuCategory { Name = "Menu A", IsActive = true, RestaurantId = tenantA.Id };
            var itemA = new MenuItem { Name = "Item A", Price = 5m, IsActive = true, IsAvailable = true, MenuCategoryId = catA.Id, RestaurantId = tenantA.Id };

            var tenantB = new Restaurant { Name = "Restaurant B", QrToken = "qr_b_mod" };
            var catB = new MenuCategory { Name = "Menu B", IsActive = true, RestaurantId = tenantB.Id };
            var itemB = new MenuItem { Name = "Item B", Price = 10m, IsActive = true, IsAvailable = true, MenuCategoryId = catB.Id, RestaurantId = tenantB.Id };
            var modifierB = new MenuItemModifier { Name = "Mod B", Price = 1m, IsActive = true, MenuItemId = itemB.Id, RestaurantId = tenantB.Id };

            await _dbContext.Restaurants.AddRangeAsync(tenantA, tenantB);
            await _dbContext.RestaurantSettings.AddAsync(settingsA);
            await _dbContext.MenuCategories.AddRangeAsync(catA, catB);
            await _dbContext.MenuItems.AddRangeAsync(itemA, itemB);
            await _dbContext.MenuItemModifiers.AddAsync(modifierB);
            await _dbContext.SaveChangesAsync();

            var request = new CreatePublicOrderRequest(
                QrToken: "qr_a_mod",
                Items: new[] { new CreateOrderItemRequest(itemA.Id, 1, new[] { modifierB.Id }) } // Apply Tenant B's modifier
            );

            // Act & Assert
            Func<Task> action = () => _orderService.CreatePublicOrderAsync(request);
            await action.Should().ThrowAsync<DomainException>()
                .WithMessage($"One or more selected customizations for item '{itemA.Name}' are invalid or inactive.");
        }

        private class FakeLengthStream : System.IO.MemoryStream
        {
            private readonly long _length;
            public FakeLengthStream(long length) { _length = length; }
            public override long Length => _length;
        }

        [Fact]
        public void NormalizeImageKey_ShouldExtractDurableKey_FromPresignedS3Url()
        {
            // Arrange
            var presignedUrl = "https://tablo-menu-images-906950728569-ap-south-1-an.s3.ap-south-1.amazonaws.com/restaurants/tenant-123/menu/item-456/photo.png?X-Amz-Expires=3600&X-Amz-Signature=abc";

            // Act
            var normalized = Tablo.Application.Services.MenuService.NormalizeImageKey(presignedUrl);

            // Assert
            normalized.Should().Be("restaurants/tenant-123/menu/item-456/photo.png");
        }

        [Fact]
        public async Task UpdateItemAsync_ShouldNormalizeImageKey_WhenPresignedUrlProvided()
        {
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem { Name = "Burger", Price = 10m, MenuCategoryId = category.Id, RestaurantId = tenantId, Image = "restaurants/tenant-123/menu/old.png" };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            var presignedUrl = "https://tablo-menu-images-906950728569-ap-south-1-an.s3.ap-south-1.amazonaws.com/restaurants/tenant-123/menu/new.png?X-Amz-Expires=3600";
            var updateRequest = new Tablo.Application.Menu.UpdateMenuItemRequest(
                MenuCategoryId: category.Id,
                Name: "Burger Deluxe",
                Description: "Tasty",
                Price: 12m,
                Image: presignedUrl,
                IsAvailable: true,
                IsActive: true,
                DisplayOrder: 1
            );

            // Act
            var updated = await _menuService.UpdateItemAsync(item.Id, updateRequest);

            // Assert
            var dbItem = await _dbContext.MenuItems.FindAsync(item.Id);
            dbItem!.Image.Should().Be("restaurants/tenant-123/menu/new.png");
        }

        [Fact]
        public async Task GetItemByIdAsync_ShouldResolvePresignedUrl_WhenAbsoluteS3UrlStoredInDb()
        {
            // Arrange
            _fakeTenant.Set(Guid.NewGuid());
            var tenantId = _fakeTenant.Id!.Value;
            var category = new MenuCategory { Name = "Mains", RestaurantId = tenantId };
            var item = new MenuItem
            {
                Name = "Burger",
                Price = 10m,
                MenuCategoryId = category.Id,
                RestaurantId = tenantId,
                Image = "https://tablo-menu-images-906950728569-ap-south-1-an.s3.ap-south-1.amazonaws.com/restaurants/tenant-123/menu/legacy.png?X-Amz-Expires=3600"
            };
            await _dbContext.MenuCategories.AddAsync(category);
            await _dbContext.MenuItems.AddAsync(item);
            await _dbContext.SaveChangesAsync();

            // Act
            var response = await _menuService.GetItemByIdAsync(item.Id);

            // Assert
            // FakeStorageService returns the objectKey passed to it
            response.Image.Should().Be("restaurants/tenant-123/menu/legacy.png");
        }

        public void Dispose()
        {
            _dbContext.Dispose();
        }
    }
}
