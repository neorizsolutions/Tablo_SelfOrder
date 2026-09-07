using FluentAssertions;
using Tablo.Application.Restaurants;
using Xunit;

namespace Tablo.UnitTests
{
    public class RestaurantValidatorTests
    {
        private readonly UpdateRestaurantRequestValidator _profileValidator;
        private readonly UpdateRestaurantSettingsRequestValidator _settingsValidator;

        public RestaurantValidatorTests()
        {
            _profileValidator = new UpdateRestaurantRequestValidator();
            _settingsValidator = new UpdateRestaurantSettingsRequestValidator();
        }

        [Fact]
        public void ProfileValidator_ShouldPass_WhenRequestIsValid()
        {
            // Arrange
            var request = new UpdateRestaurantRequest(
                Name: "Valid Restaurant Name",
                Address: "123 Valid St",
                Phone: "+1234567890",
                Logo: "https://logo.url/logo.png"
            );

            // Act
            var result = _profileValidator.Validate(request);

            // Assert
            result.IsValid.Should().BeTrue();
        }

        [Fact]
        public void ProfileValidator_ShouldFail_WhenNameIsEmptyOrTooLong()
        {
            // Arrange
            var emptyNameReq = new UpdateRestaurantRequest("", "Address", "123", "logo");
            var longNameReq = new UpdateRestaurantRequest(new string('a', 101), "Address", "123", "logo");

            // Act & Assert
            _profileValidator.Validate(emptyNameReq).IsValid.Should().BeFalse();
            _profileValidator.Validate(longNameReq).IsValid.Should().BeFalse();
        }

        [Fact]
        public void SettingsValidator_ShouldPass_WhenRequestIsValid()
        {
            // Arrange
            var request = new UpdateRestaurantSettingsRequest(
                Currency: "USD",
                Timezone: "EST",
                OrderingEnabled: true,
                TaxEnabled: true,
                TaxRate: 15.5m,
                ServiceChargeEnabled: true,
                ServiceChargeRate: 10.0m
            );

            // Act
            var result = _settingsValidator.Validate(request);

            // Assert
            result.IsValid.Should().BeTrue();
        }

        [Fact]
        public void SettingsValidator_ShouldFail_WhenTaxOrServiceChargeAreNegativeOrTooHigh()
        {
            // Arrange
            var negativeTaxReq = new UpdateRestaurantSettingsRequest("USD", "UTC", true, true, -1.0m, false, 5.0m);
            var highTaxReq = new UpdateRestaurantSettingsRequest("USD", "UTC", true, true, 101.0m, false, 5.0m);
            var negativeServiceReq = new UpdateRestaurantSettingsRequest("USD", "UTC", true, false, 5.0m, true, -2.5m);
            var highServiceReq = new UpdateRestaurantSettingsRequest("USD", "UTC", true, false, 5.0m, true, 105.0m);

            // Act & Assert
            _settingsValidator.Validate(negativeTaxReq).IsValid.Should().BeFalse();
            _settingsValidator.Validate(highTaxReq).IsValid.Should().BeFalse();
            _settingsValidator.Validate(negativeServiceReq).IsValid.Should().BeFalse();
            _settingsValidator.Validate(highServiceReq).IsValid.Should().BeFalse();
        }

        [Fact]
        public void SettingsValidator_ShouldFail_WhenCurrencyOrTimezoneAreEmptyOrTooLong()
        {
            // Arrange
            var emptyCurrencyReq = new UpdateRestaurantSettingsRequest("", "UTC", true, false, 0m, false, 0m);
            var longCurrencyReq = new UpdateRestaurantSettingsRequest(new string('c', 11), "UTC", true, false, 0m, false, 0m);
            var emptyTimezoneReq = new UpdateRestaurantSettingsRequest("USD", "", true, false, 0m, false, 0m);
            var longTimezoneReq = new UpdateRestaurantSettingsRequest("USD", new string('t', 51), true, false, 0m, false, 0m);

            // Act & Assert
            _settingsValidator.Validate(emptyCurrencyReq).IsValid.Should().BeFalse();
            _settingsValidator.Validate(longCurrencyReq).IsValid.Should().BeFalse();
            _settingsValidator.Validate(emptyTimezoneReq).IsValid.Should().BeFalse();
            _settingsValidator.Validate(longTimezoneReq).IsValid.Should().BeFalse();
        }
    }
}
