using FluentValidation;

namespace Tablu.Application.Employees.Commands.CreateEmployee
{
    public class CreateEmployeeRequestValidator : AbstractValidator<CreateEmployeeRequest>
    {
        public CreateEmployeeRequestValidator()
        {
            RuleFor(x => x.Username)
                .NotEmpty().WithMessage("Username is required.")
                .MaximumLength(50).WithMessage("Username cannot exceed 50 characters.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("A valid email is required.")
                .MaximumLength(100).WithMessage("Email cannot exceed 100 characters.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required.")
                .MinimumLength(6).WithMessage("Password must be at least 6 characters.");

            RuleFor(x => x.RoleName)
                .NotEmpty().WithMessage("Role is required.")
                .Must(r => r == "Manager" || r == "Kitchen" || r == "Waiter")
                .WithMessage("Role must be Manager, Kitchen, or Waiter.");
        }
    }
}
