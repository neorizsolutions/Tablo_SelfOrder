using FluentValidation;

namespace Tablu.Application.Tables
{
    public class UpdateTableRequestValidator : AbstractValidator<UpdateTableRequest>
    {
        public UpdateTableRequestValidator()
        {
            RuleFor(x => x.TableNumber)
                .NotEmpty().WithMessage("Table number/name is required.")
                .MaximumLength(50).WithMessage("Table number/name cannot exceed 50 characters.");
        }
    }
}
