using System.Threading.Tasks;
using FluentAssertions;
using FluentValidation;
using Xunit;

namespace Tablu.UnitTests
{
    public class ValidationTests
    {
        public class TestModel
        {
            public string? Name { get; set; }
            public int Age { get; set; }
        }

        public class TestModelValidator : AbstractValidator<TestModel>
        {
            public TestModelValidator()
            {
                RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required");
                RuleFor(x => x.Age).GreaterThan(18).WithMessage("Age must be greater than 18");
            }
        }

        [Fact]
        public async Task TestModelValidator_ShouldFail_WhenNameIsEmptyOrAgeIsUnder18()
        {
            // Arrange
            var validator = new TestModelValidator();
            var model = new TestModel { Name = "", Age = 15 };

            // Act
            var result = await validator.ValidateAsync(model);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(x => x.PropertyName == "Name" && x.ErrorMessage == "Name is required");
            result.Errors.Should().Contain(x => x.PropertyName == "Age" && x.ErrorMessage == "Age must be greater than 18");
        }

        [Fact]
        public async Task TestModelValidator_ShouldSucceed_WhenModelIsValid()
        {
            // Arrange
            var validator = new TestModelValidator();
            var model = new TestModel { Name = "John", Age = 25 };

            // Act
            var result = await validator.ValidateAsync(model);

            // Assert
            result.IsValid.Should().BeTrue();
        }
    }
}
