using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Common.Models;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Infrastructure.Persistence;
using Xunit;

namespace Tablo.IntegrationTests.Orders
{
    public class OrderPaginationTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public OrderPaginationTests(TabloWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private async Task SeedDataAsync(ApplicationDbContext db, Guid tenantId, Guid otherTenantId)
        {
            var baseDate = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            
            var ownerId = Guid.NewGuid().ToString();

            // Seed Restaurants
            db.Restaurants.Add(new Restaurant
            {
                Id = tenantId,
                Name = "Tenant 1",
                QrToken = Guid.NewGuid().ToString("N")
            });

            db.Restaurants.Add(new Restaurant
            {
                Id = otherTenantId,
                Name = "Tenant 2",
                QrToken = Guid.NewGuid().ToString("N")
            });

            await db.SaveChangesAsync();

            // Seed 25 orders for tenantId
            for (int i = 1; i <= 25; i++)
            {
                db.Orders.Add(new Order
                {
                    Id = Guid.NewGuid(),
                    RestaurantId = tenantId,
                    OrderNumber = $"ORD-TEST-{i:D3}",
                    PublicOrderToken = Guid.NewGuid().ToString("N"),
                    Status = OrderStatus.Paid,
                    PaymentStatus = PaymentStatus.Paid,
                    CreatedUtc = baseDate.AddMinutes(i),
                    Subtotal = 100,
                    Total = 100
                });
            }

            // Seed 5 orders for otherTenantId
            for (int i = 1; i <= 5; i++)
            {
                db.Orders.Add(new Order
                {
                    Id = Guid.NewGuid(),
                    RestaurantId = otherTenantId,
                    OrderNumber = $"ORD-OTHER-{i:D3}",
                    PublicOrderToken = Guid.NewGuid().ToString("N"),
                    Status = OrderStatus.Paid,
                    PaymentStatus = PaymentStatus.Paid,
                    CreatedUtc = baseDate.AddMinutes(i),
                    Subtotal = 100,
                    Total = 100
                });
            }

            await db.SaveChangesAsync();
        }

        private IOrderService GetServiceForTenant(IServiceProvider sp, Guid tenantId)
        {
            var dbContext = sp.GetRequiredService<ApplicationDbContext>();
            var currentTenant = sp.GetRequiredService<ICurrentTenant>();
            
            var tenantSetter = currentTenant.GetType().GetProperty("Id");
            if (tenantSetter != null && tenantSetter.CanWrite)
            {
                tenantSetter.SetValue(currentTenant, tenantId);
                return sp.GetRequiredService<IOrderService>();
            }
            
            var inventoryNotifier = sp.GetRequiredService<IInventoryNotifier>();
            var storageService = sp.GetRequiredService<IStorageService>();
            
            return new Tablo.Application.Services.OrderService(
                dbContext, 
                new FakeCurrentTenant { Id = tenantId },
                inventoryNotifier,
                storageService);
        }

        [Fact]
        public async Task GetOrdersAsync_ReturnsFirstPage_WithDefaultPageSize()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tenantId = Guid.NewGuid();
            var otherTenantId = Guid.NewGuid();
            await SeedDataAsync(dbContext, tenantId, otherTenantId);

            var service = GetServiceForTenant(scope.ServiceProvider, tenantId);
            var request = new PagedRequest { Page = 1 }; // Default page size is 20

            // Act
            var result = await service.GetOrdersAsync(request);

            // Assert
            result.Should().NotBeNull();
            result.TotalCount.Should().Be(25);
            result.TotalPages.Should().Be(2); // 25 / 20 = 2
            result.Page.Should().Be(1);
            result.PageSize.Should().Be(20);
            result.Items.Should().HaveCount(20);

            // Highest CreatedUtc first (descending order)
            result.Items.First().OrderNumber.Should().Be("ORD-TEST-025");
            result.Items.Last().OrderNumber.Should().Be("ORD-TEST-006");
        }

        [Fact]
        public async Task GetOrdersAsync_ReturnsSecondPage_Correctly()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tenantId = Guid.NewGuid();
            var otherTenantId = Guid.NewGuid();
            await SeedDataAsync(dbContext, tenantId, otherTenantId);

            var service = GetServiceForTenant(scope.ServiceProvider, tenantId);
            var request = new PagedRequest { Page = 2 };

            // Act
            var result = await service.GetOrdersAsync(request);

            // Assert
            result.TotalCount.Should().Be(25);
            result.Page.Should().Be(2);
            result.Items.Should().HaveCount(5);
            result.Items.First().OrderNumber.Should().Be("ORD-TEST-005");
            result.Items.Last().OrderNumber.Should().Be("ORD-TEST-001");
        }

        [Fact]
        public async Task GetOrdersAsync_WithLargePageSize_ClampsToMaxPageSize()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tenantId = Guid.NewGuid();
            var otherTenantId = Guid.NewGuid();
            await SeedDataAsync(dbContext, tenantId, otherTenantId);

            var service = GetServiceForTenant(scope.ServiceProvider, tenantId);
            
            // Try to request 500 items, should be clamped to 100 by PagedRequest
            var request = new PagedRequest { Page = 1, PageSize = 500 }; 
            request.PageSize.Should().Be(100);

            // Act
            var result = await service.GetOrdersAsync(request);

            // Assert
            result.PageSize.Should().Be(100);
            result.Items.Should().HaveCount(25);
        }

        [Fact]
        public async Task GetOrdersAsync_EmptyPage_ReturnsEmptyList()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tenantId = Guid.NewGuid();
            var otherTenantId = Guid.NewGuid();
            await SeedDataAsync(dbContext, tenantId, otherTenantId);

            var service = GetServiceForTenant(scope.ServiceProvider, tenantId);
            var request = new PagedRequest { Page = 3 }; // Only 2 pages exist

            // Act
            var result = await service.GetOrdersAsync(request);

            // Assert
            result.TotalCount.Should().Be(25);
            result.Page.Should().Be(3);
            result.Items.Should().BeEmpty();
        }
    }
}
