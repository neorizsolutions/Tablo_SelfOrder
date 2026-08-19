using FluentValidation;

namespace Tablu.Application.Restaurants
{
    public class UpdateRestaurantSettingsRequestValidator : AbstractValidator<UpdateRestaurantSettingsRequest>
    {
        public UpdateRestaurantSettingsRequestValidator()
        {
            RuleFor(x => x.Currency)
                .NotEmpty().WithMessage("Currency is required.")
                .MaximumLength(10).WithMessage("Currency cannot exceed 10 characters.");

            RuleFor(x => x.Timezone)
                .NotEmpty().WithMessage("Timezone is required.")
                .MaximumLength(50).WithMessage("Timezone cannot exceed 50 characters.");

            RuleFor(x => x.TaxRate)
                .GreaterThanOrEqualTo(0).WithMessage("Tax rate cannot be negative.")
                .LessThanOrEqualTo(100).WithMessage("Tax rate cannot exceed 100%.");

            RuleFor(x => x.ServiceChargeRate)
                .GreaterThanOrEqualTo(0).WithMessage("Service charge rate cannot be negative.")
                .LessThanOrEqualTo(100).WithMessage("Service charge rate cannot exceed 100%.");
        }
    }
}
