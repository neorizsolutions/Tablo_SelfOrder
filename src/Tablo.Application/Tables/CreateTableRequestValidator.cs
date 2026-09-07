using FluentValidation;

namespace Tablo.Application.Tables
{
    public class CreateTableRequestValidator : AbstractValidator<CreateTableRequest>
    {
        public CreateTableRequestValidator()
        {
            RuleFor(x => x.TableNumber)
                .NotEmpty().WithMessage("Table number/name is required.")
                .MaximumLength(50).WithMessage("Table number/name cannot exceed 50 characters.");
        }
    }
}
