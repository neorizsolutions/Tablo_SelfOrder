using FluentAssertions;
using Tablu.Application.Tables;
using Xunit;

namespace Tablu.UnitTests
{
    public class TableValidatorTests
    {
        private readonly CreateTableRequestValidator _createValidator;
        private readonly UpdateTableRequestValidator _updateValidator;

        public TableValidatorTests()
        {
            _createValidator = new CreateTableRequestValidator();
            _updateValidator = new UpdateTableRequestValidator();
        }

        [Fact]
        public void CreateValidator_ShouldPass_WhenRequestIsValid()
        {
            // Arrange
            var request = new CreateTableRequest(TableNumber: "Table 123", IsActive: true);

            // Act
            var result = _createValidator.Validate(request);

            // Assert
            result.IsValid.Should().BeTrue();
        }

        [Fact]
        public void CreateValidator_ShouldFail_WhenTableNumberIsEmptyOrTooLong()
        {
            // Arrange
            var emptyReq = new CreateTableRequest("");
            var longReq = new CreateTableRequest(new string('a', 51));

            // Act & Assert
            _createValidator.Validate(emptyReq).IsValid.Should().BeFalse();
            _createValidator.Validate(longReq).IsValid.Should().BeFalse();
        }

        [Fact]
        public void UpdateValidator_ShouldPass_WhenRequestIsValid()
        {
            // Arrange
            var request = new UpdateTableRequest(TableNumber: "VIP-01", IsActive: false);

            // Act
            var result = _updateValidator.Validate(request);

            // Assert
            result.IsValid.Should().BeTrue();
        }

        [Fact]
        public void UpdateValidator_ShouldFail_WhenTableNumberIsEmptyOrTooLong()
        {
            // Arrange
            var emptyReq = new UpdateTableRequest("", true);
            var longReq = new UpdateTableRequest(new string('b', 51), false);

            // Act & Assert
            _updateValidator.Validate(emptyReq).IsValid.Should().BeFalse();
            _updateValidator.Validate(longReq).IsValid.Should().BeFalse();
        }
    }
}
