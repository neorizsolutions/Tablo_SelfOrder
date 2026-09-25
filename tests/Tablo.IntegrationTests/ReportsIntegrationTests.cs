using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Tablo.Application.Common.Interfaces;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Infrastructure.Persistence;
using Xunit;

namespace Tablo.IntegrationTests
{
    public class FakeCurrentTenant : ICurrentTenant
    {
        public Guid? Id { get; set; }
        public bool IsTenantSet => Id.HasValue;

        public void Set(Guid tenantId)
        {
            Id = tenantId;
        }

        public void Clear()
        {
            Id = null;
        }
    }

    public class ReportsIntegrationTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public ReportsIntegrationTests(TabloWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task ReportsService_ShouldExecuteProjection_AgainstRelationalPostgreSQL()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var currentTenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();
            var reportsService = scope.ServiceProvider.GetRequiredService<IReportsService>();

            var tenantId = Guid.NewGuid();

            // Simulate the context setting for the request
            var tenantSetter = currentTenant.GetType().GetProperty("Id");
            if (tenantSetter != null && tenantSetter.CanWrite)
            {
                tenantSetter.SetValue(currentTenant, tenantId);
            }
            else
            {
                reportsService = new Tablo.Application.Services.ReportsService(dbContext, new FakeCurrentTenant { Id = tenantId });
            }

            var restaurant = new Restaurant { Id = tenantId, Name = "Test Restro", QrToken = Guid.NewGuid().ToString(), IsActive = true };
            await dbContext.Restaurants.AddAsync(restaurant);

            var category = new MenuCategory { Id = Guid.NewGuid(), Name = "Drinks", RestaurantId = tenantId, IsActive = true };
            var item = new MenuItem { Id = Guid.NewGuid(), Name = "Cola", Price = 5m, MenuCategoryId = category.Id, RestaurantId = tenantId, IsActive = true, IsAvailable = true, Category = category };
            
            await dbContext.MenuCategories.AddAsync(category);
            await dbContext.MenuItems.AddAsync(item);
            
            var orderItem = new OrderItem 
            { 
                Id = Guid.NewGuid(), 
                RestaurantId = tenantId, 
                MenuItemId = item.Id, 
                ItemName = "Cola", 
                Quantity = 3, 
                LineTotal = 15m, 
                MenuItem = item
            };

            var order = new Order
            {
                Id = Guid.NewGuid(),
                RestaurantId = tenantId,
                CreatedUtc = DateTime.UtcNow,
                Status = OrderStatus.Paid,
                PaymentStatus = PaymentStatus.Paid,
                Total = 15m,
                Subtotal = 15m,
                OrderNumber = "ORD-TEST-123",
                Items = new List<OrderItem> { orderItem }
            };

            orderItem.OrderId = order.Id;
            orderItem.Order = order;

            await dbContext.Orders.AddAsync(order);
            await dbContext.OrderItems.AddAsync(orderItem);
            await dbContext.SaveChangesAsync();

            // Act
            var result = await reportsService.GetReportsSummaryAsync(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));

            // Assert
            result.Should().NotBeNull();
            result.TotalOrders.Should().Be(1);
            result.CompletedOrders.Should().Be(1);
            result.TotalRevenue.Should().Be(15m);
            result.AverageOrderValue.Should().Be(15m);
            result.TotalItemsSold.Should().Be(3);
            
            result.PopularItems.Should().HaveCount(1);
            result.PopularItems.First().ItemName.Should().Be("Cola");
            result.PopularItems.First().Quantity.Should().Be(3);

            result.CategorySales.Should().HaveCount(1);
            result.CategorySales.First().CategoryName.Should().Be("Drinks");
            result.CategorySales.First().Revenue.Should().Be(15m);
            result.CategorySales.First().PercentageOfSales.Should().Be(100m);
            
            result.DailySales.Should().HaveCount(1);
        }

        [Fact]
        public async Task GetReportsSummaryAsync_ShouldAggregatePaymentSummary_InSQL()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var reportsService = scope.ServiceProvider.GetRequiredService<IReportsService>();

            var tenantId = Guid.NewGuid();

            var restaurant = new Restaurant { Id = tenantId, Name = "Payment Restro", QrToken = Guid.NewGuid().ToString(), IsActive = true };
            await dbContext.Restaurants.AddAsync(restaurant);

            // Using the fallback injection
            reportsService = new Tablo.Application.Services.ReportsService(dbContext, new FakeCurrentTenant { Id = tenantId });

            var baseTime = DateTime.UtcNow;
            var dummyOrder1 = new Order { Id = Guid.NewGuid(), RestaurantId = tenantId, CreatedUtc = baseTime, Status = OrderStatus.Paid, PaymentStatus = PaymentStatus.Paid, Total = 100m, OrderNumber = "D1", PublicOrderToken = Guid.NewGuid().ToString() };
            
            var otherTenantId = Guid.NewGuid();
            var otherRestaurant = new Restaurant { Id = otherTenantId, Name = "Other Restro", QrToken = Guid.NewGuid().ToString(), IsActive = true };
            await dbContext.Restaurants.AddAsync(otherRestaurant);
            
            var dummyOrderOther = new Order { Id = Guid.NewGuid(), RestaurantId = otherTenantId, CreatedUtc = baseTime, Status = OrderStatus.Paid, PaymentStatus = PaymentStatus.Paid, Total = 100m, OrderNumber = "D2", PublicOrderToken = Guid.NewGuid().ToString() };
            await dbContext.Orders.AddRangeAsync(dummyOrder1, dummyOrderOther);
            
            await dbContext.SaveChangesAsync();
            await dbContext.SaveChangesAsync();

            // TEST 1: Two successful Razorpay payments for the same restaurant
            await dbContext.Payments.AddRangeAsync(
                new Payment { Id = Guid.NewGuid(), RestaurantId = tenantId, OrderId = dummyOrder1.Id, Amount = 10m, Gateway = "Razorpay", Status = PaymentStatus.Paid, CreatedUtc = baseTime, TransactionId = Guid.NewGuid().ToString() },
                new Payment { Id = Guid.NewGuid(), RestaurantId = tenantId, OrderId = dummyOrder1.Id, Amount = 20m, Gateway = "Razorpay", Status = PaymentStatus.Paid, CreatedUtc = baseTime, TransactionId = Guid.NewGuid().ToString() }
            );

            // TEST 2: Multiple gateways for the same restaurant
            await dbContext.Payments.AddAsync(
                new Payment { Id = Guid.NewGuid(), RestaurantId = tenantId, OrderId = dummyOrder1.Id, Amount = 30m, Gateway = "Stripe", Status = PaymentStatus.Paid, CreatedUtc = baseTime, TransactionId = Guid.NewGuid().ToString() }
            );

            // TEST 3: Null/empty/whitespace Gateway (normalized to Razorpay)
            await dbContext.Payments.AddRangeAsync(
                new Payment { Id = Guid.NewGuid(), RestaurantId = tenantId, OrderId = dummyOrder1.Id, Amount = 5m, Gateway = "", Status = PaymentStatus.Paid, CreatedUtc = baseTime, TransactionId = Guid.NewGuid().ToString() },
                new Payment { Id = Guid.NewGuid(), RestaurantId = tenantId, OrderId = dummyOrder1.Id, Amount = 7m, Gateway = "   ", Status = PaymentStatus.Paid, CreatedUtc = baseTime, TransactionId = Guid.NewGuid().ToString() }
            );

            // TEST 4: Payment from another restaurant (Excluded)
            await dbContext.Payments.AddAsync(
                new Payment { Id = Guid.NewGuid(), RestaurantId = otherTenantId, OrderId = dummyOrderOther.Id, Amount = 100m, Gateway = "Razorpay", Status = PaymentStatus.Paid, CreatedUtc = baseTime, TransactionId = Guid.NewGuid().ToString() }
            );

            // TEST 5: Payment outside requested date range (Excluded)
            await dbContext.Payments.AddAsync(
                new Payment { Id = Guid.NewGuid(), RestaurantId = tenantId, OrderId = dummyOrder1.Id, Amount = 50m, Gateway = "Razorpay", Status = PaymentStatus.Paid, CreatedUtc = baseTime.AddDays(-10), TransactionId = Guid.NewGuid().ToString() }
            );

            // TEST 6: Non-paid payment (Excluded)
            await dbContext.Payments.AddRangeAsync(
                new Payment { Id = Guid.NewGuid(), RestaurantId = tenantId, OrderId = dummyOrder1.Id, Amount = 15m, Gateway = "Razorpay", Status = PaymentStatus.Pending, CreatedUtc = baseTime, TransactionId = Guid.NewGuid().ToString() },
                new Payment { Id = Guid.NewGuid(), RestaurantId = tenantId, OrderId = dummyOrder1.Id, Amount = 25m, Gateway = "Stripe", Status = PaymentStatus.Failed, CreatedUtc = baseTime, TransactionId = Guid.NewGuid().ToString() }
            );

            await dbContext.SaveChangesAsync();

            // Act
            var result = await reportsService.GetReportsSummaryAsync(baseTime.AddDays(-1), baseTime.AddDays(1));

            // Assert
            result.PaymentSummary.Should().NotBeNull();
            result.PaymentSummary.Should().HaveCount(2); // Razorpay and Stripe

            var razorpay = result.PaymentSummary.Single(p => p.Gateway == "Razorpay");
            razorpay.Count.Should().Be(4); // 2 exact, 1 null, 1 whitespace
            razorpay.TotalAmount.Should().Be(10m + 20m + 5m + 7m);

            var stripe = result.PaymentSummary.Single(p => p.Gateway == "Stripe");
            stripe.Count.Should().Be(1);
            stripe.TotalAmount.Should().Be(30m);
        }

        [Fact]
        public async Task GetReportsSummaryAsync_ShouldReturnEmptyPaymentSummary_WhenNoMatchingPayments()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tenantId = Guid.NewGuid();

            var restaurant = new Restaurant { Id = tenantId, Name = "Empty Restro", QrToken = Guid.NewGuid().ToString(), IsActive = true };
            await dbContext.Restaurants.AddAsync(restaurant);
            await dbContext.SaveChangesAsync();

            var reportsService = new Tablo.Application.Services.ReportsService(dbContext, new FakeCurrentTenant { Id = tenantId });

            // Act
            var result = await reportsService.GetReportsSummaryAsync(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));

            // Assert
            result.PaymentSummary.Should().NotBeNull();
            result.PaymentSummary.Should().BeEmpty();
        }
    }
}
