using FluentValidation;

namespace Tablu.Application.Orders
{
    public class CreatePublicOrderRequestValidator : AbstractValidator<CreatePublicOrderRequest>
    {
        public CreatePublicOrderRequestValidator()
        {
            RuleFor(x => x.QrToken)
                .NotEmpty().WithMessage("QR Token is required.");

            RuleFor(x => x.Items)
                .NotEmpty().WithMessage("Order must contain at least one item.");

            RuleForEach(x => x.Items)
                .SetValidator(new CreateOrderItemRequestValidator());
        }
    }
}
