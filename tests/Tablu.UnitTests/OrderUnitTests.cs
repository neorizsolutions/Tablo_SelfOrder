using System;
using FluentAssertions;
using Tablu.Domain.Entities;
using Tablu.Domain.Enums;
using Tablu.Domain.Exceptions;
using Xunit;

namespace Tablu.UnitTests
{
    public class OrderUnitTests
    {
        [Fact]
        public void OrderStateMachine_ShouldSucceed_WhenTransitionIsValid()
        {
            // Arrange
            var order = new Order { Status = OrderStatus.Placed };

            // Act & Assert
            order.Accept();
            order.Status.Should().Be(OrderStatus.Accepted);

            order.StartPreparing();
            order.Status.Should().Be(OrderStatus.Preparing);

            order.MarkReady();
            order.Status.Should().Be(OrderStatus.Ready);

            order.Serve();
            order.Status.Should().Be(OrderStatus.Served);
        }

        [Fact]
        public void OrderStateMachine_ShouldThrowException_WhenTransitionIsInvalid()
        {
            // Arrange
            var order = new Order { Status = OrderStatus.Placed };

            // Act & Assert
            // Skip Accepted and Preparing, try to serve immediately
            Action serveAction = () => order.Serve();
            serveAction.Should().Throw<DomainException>()
                .WithMessage("Cannot transition order from Placed to Served. Order must be Ready.");

            order.Accept();
            Action serveAction2 = () => order.Serve();
            serveAction2.Should().Throw<DomainException>()
                .WithMessage("Cannot transition order from Accepted to Served. Order must be Ready.");
        }

        [Fact]
        public void OrderCancellation_ShouldSucceed_WhenOrderIsPlacedOrAccepted()
        {
            // Arrange
            var orderPlaced = new Order { Status = OrderStatus.Placed };
            var orderAccepted = new Order { Status = OrderStatus.Accepted };

            // Act
            orderPlaced.Cancel();
            orderAccepted.Cancel();

            // Assert
            orderPlaced.Status.Should().Be(OrderStatus.Cancelled);
            orderAccepted.Status.Should().Be(OrderStatus.Cancelled);
        }

        [Fact]
        public void OrderCancellation_ShouldThrowException_WhenOrderIsPreparingOrLater()
        {
            // Arrange
            var order = new Order { Status = OrderStatus.Preparing };

            // Act & Assert
            Action cancelAction = () => order.Cancel();
            cancelAction.Should().Throw<DomainException>()
                .WithMessage("Cannot cancel order that is in Preparing state. Only Placed or Accepted orders can be cancelled.");
        }

        [Fact]
        public void OrderCancellation_ShouldBeTerminal_AndRejectFurtherTransitions()
        {
            // Arrange
            var order = new Order { Status = OrderStatus.Placed };
            order.Cancel();

            // Act & Assert
            Action acceptAction = () => order.Accept();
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
    }
}
