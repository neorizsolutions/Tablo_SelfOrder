using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Tablo.Domain.Entities;
using Tablo.Domain.Exceptions;
using Tablo.Infrastructure.Services.Payments;
using Xunit;

namespace Tablo.UnitTests
{
    public class RazorpayPaymentProviderTests
    {
        [Fact]
        public async Task CreatePaymentIntentAsync_ShouldThrowDomainException_WhenCredentialsAreEmpty()
        {
            // Arrange
            var provider = new RazorpayPaymentProvider();
            var order = new Order { Id = Guid.NewGuid(), Total = 100m };
            var settings = new RestaurantSettings
            {
                PaymentApiKey = "",
                PaymentApiSecret = ""
            };

            // Act
            Func<Task> act = async () => await provider.CreatePaymentIntentAsync(order, settings, CancellationToken.None);

            // Assert
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("Razorpay payment gateway requires reconfiguration.");
        }

        [Fact]
        public async Task CreatePaymentIntentAsync_ShouldThrowDomainException_WhenCredentialsAreInvalidFormat()
        {
            // Arrange
            var provider = new RazorpayPaymentProvider();
            var order = new Order { Id = Guid.NewGuid(), Total = 100m };
            var settings = new RestaurantSettings
            {
                PaymentApiKey = "CfDJ8M-fake-encrypted-string-1234567890", // Not starting with rzp_
                PaymentApiSecret = "some-secret"
            };

            // Act
            Func<Task> act = async () => await provider.CreatePaymentIntentAsync(order, settings, CancellationToken.None);

            // Assert
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("Razorpay payment gateway requires reconfiguration.");
        }
    }
}
