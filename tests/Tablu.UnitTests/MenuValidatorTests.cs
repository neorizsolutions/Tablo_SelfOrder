using System;
using FluentAssertions;
using Tablu.Application.Menu;
using Xunit;

namespace Tablu.UnitTests
{
    public class MenuValidatorTests
    {
        private readonly CreateMenuCategoryRequestValidator _createCategoryValidator;
        private readonly UpdateMenuCategoryRequestValidator _updateCategoryValidator;
        private readonly CreateMenuItemRequestValidator _createItemValidator;
        private readonly UpdateMenuItemRequestValidator _updateItemValidator;

        public MenuValidatorTests()
        {
            _createCategoryValidator = new CreateMenuCategoryRequestValidator();
            _updateCategoryValidator = new UpdateMenuCategoryRequestValidator();
            _createItemValidator = new CreateMenuItemRequestValidator();
            _updateItemValidator = new UpdateMenuItemRequestValidator();
        }

        [Fact]
        public void CreateCategoryValidator_ShouldPass_WhenRequestIsValid()
        {
            var request = new CreateMenuCategoryRequest(Name: "Main Course", Description: "Tasty main dishes", DisplayOrder: 1);
            _createCategoryValidator.Validate(request).IsValid.Should().BeTrue();
        }

        [Fact]
        public void CreateCategoryValidator_ShouldFail_WhenNameIsEmptyOrTooLong()
        {
            var emptyRequest = new CreateMenuCategoryRequest("");
            var longRequest = new CreateMenuCategoryRequest(new string('c', 101));

            _createCategoryValidator.Validate(emptyRequest).IsValid.Should().BeFalse();
            _createCategoryValidator.Validate(longRequest).IsValid.Should().BeFalse();
        }

        [Fact]
        public void CreateItemValidator_ShouldPass_WhenRequestIsValid()
        {
            var request = new CreateMenuItemRequest(
                MenuCategoryId: Guid.NewGuid(),
                Name: "Butter Chicken",
                Description: "Creamy tomato based chicken curry",
                Price: 220.00m,
                Image: "https://tablu.com/images/butter_chicken.jpg",
                IsAvailable: true,
                DisplayOrder: 2
            );

            _createItemValidator.Validate(request).IsValid.Should().BeTrue();
        }

        [Fact]
        public void CreateItemValidator_ShouldFail_WhenPriceIsNegative()
        {
            var request = new CreateMenuItemRequest(
                MenuCategoryId: Guid.NewGuid(),
                Name: "Butter Chicken",
                Description: "Creamy tomato based chicken curry",
                Price: -10.00m,
                Image: null
            );

            _createItemValidator.Validate(request).IsValid.Should().BeFalse();
        }

        [Fact]
        public void CreateItemValidator_ShouldFail_WhenNameIsEmptyOrTooLong()
        {
            var emptyRequest = new CreateMenuItemRequest(Guid.NewGuid(), "", null, 10m, null);
            var longRequest = new CreateMenuItemRequest(Guid.NewGuid(), new string('i', 151), null, 10m, null);

            _createItemValidator.Validate(emptyRequest).IsValid.Should().BeFalse();
            _createItemValidator.Validate(longRequest).IsValid.Should().BeFalse();
        }
    }
}
