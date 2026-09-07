using System;
using FluentAssertions;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;
using Xunit;

namespace Tablo.UnitTests
{
    public class OrderUnitTests
    {
        [Fact]
        public void OrderStateMachine_ShouldSucceed_WhenTransitionIsValid()
        {
            // Arrange
            var order = new Order { Status = OrderStatus.PendingPayment };

            // Act & Assert
            order.MarkPaid();
            order.Status.Should().Be(OrderStatus.Paid);
            order.PaymentStatus.Should().Be(PaymentStatus.Paid);
        }

        [Fact]
        public void OrderStateMachine_ShouldThrowException_WhenTransitionIsInvalid()
        {
            // Arrange
            var order = new Order { Status = OrderStatus.Paid };

            // Act & Assert
            Action markPaidAction = () => order.MarkPaid();
            markPaidAction.Should().Throw<DomainException>()
                .WithMessage("Cannot mark order as Paid from Paid state. Order must be PendingPayment.");
        }

        [Fact]
        public void OrderCancellation_ShouldSucceed_WhenOrderIsPendingOrFailed()
        {
            // Arrange
            var orderPending = new Order { Status = OrderStatus.PendingPayment };
            var orderFailed = new Order { Status = OrderStatus.PaymentFailed };

            // Act
            orderPending.Cancel();
            orderFailed.Cancel();

            // Assert
            orderPending.Status.Should().Be(OrderStatus.Cancelled);
            orderFailed.Status.Should().Be(OrderStatus.Cancelled);
        }

        [Fact]
        public void OrderCancellation_ShouldThrowException_WhenOrderIsPaid()
        {
            // Arrange
            var order = new Order { Status = OrderStatus.Paid };

            // Act & Assert
            Action cancelAction = () => order.Cancel();
            cancelAction.Should().Throw<DomainException>()
                .WithMessage("Cannot cancel order that is in Paid state. Only PendingPayment or PaymentFailed orders can be cancelled.");
        }

        [Fact]
        public void OrderCancellation_ShouldBeTerminal_AndRejectFurtherTransitions()
        {
            // Arrange
            var order = new Order { Status = OrderStatus.PendingPayment };
            order.Cancel();

            // Act & Assert
            Action acceptAction = () => order.MarkPaid();
            acceptAction.Should().Throw<DomainException>();
        }

        [Fact]
        public void OrderItemPriceSnapshot_ShouldRemainUnchanged_WhenSourceMenuItemPriceChanges()
        {
            // Arrange
            var menuItem = new MenuItem { Id = Guid.NewGuid(), Name = "Paneer Tikka", Price = 150.00m };
            var orderItem = new OrderItem
            {
                MenuItemId = menuItem.Id,
                ItemName = menuItem.Name,
                UnitPrice = menuItem.Price,
                Quantity = 2,
                LineTotal = menuItem.Price * 2
            };

            // Act
            menuItem.Price = 180.00m;
            menuItem.Name = "Special Paneer Tikka";

            // Assert
            orderItem.UnitPrice.Should().Be(150.00m);
            orderItem.ItemName.Should().Be("Paneer Tikka");
            orderItem.LineTotal.Should().Be(300.00m);
        }

        [Fact]
        public void Order_ShouldSupportOptionalTable_AndDefaultQServeEnums()
        {
            // Arrange & Act
            var order = new Order
            {
                RestaurantTableId = null,
                Table = null,
                Channel = OrderChannel.SelfService,
                FulfillmentType = FulfillmentType.Pickup,
                PaymentStatus = PaymentStatus.Pending
            };

            // Assert
            order.RestaurantTableId.Should().BeNull();
            order.Table.Should().BeNull();
            order.Channel.Should().Be(OrderChannel.SelfService);
            order.FulfillmentType.Should().Be(FulfillmentType.Pickup);
            order.PaymentStatus.Should().Be(PaymentStatus.Pending);
        }
    }
}
