using FluentValidation;

namespace Tablu.Application.Menu
{
    public class CreateMenuItemRequestValidator : AbstractValidator<CreateMenuItemRequest>
    {
        public CreateMenuItemRequestValidator()
        {
            RuleFor(x => x.MenuCategoryId)
                .NotEmpty().WithMessage("Menu category is required.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Menu item name is required.")
                .MaximumLength(150).WithMessage("Menu item name cannot exceed 150 characters.");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Menu item description cannot exceed 1000 characters.");

            RuleFor(x => x.Price)
                .GreaterThanOrEqualTo(0).WithMessage("Menu item price cannot be negative.");

            RuleFor(x => x.Image)
                .MaximumLength(500).WithMessage("Image reference URL/path cannot exceed 500 characters.");

            RuleFor(x => x.DisplayOrder)
                .GreaterThanOrEqualTo(0).WithMessage("Display order cannot be negative.");
        }
    }
}
