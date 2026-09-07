using FluentValidation;

namespace Tablo.Application.Menu
{
    public class UpdateAvailabilityRequestValidator : AbstractValidator<UpdateAvailabilityRequest>
    {
        public UpdateAvailabilityRequestValidator()
        {
            // Boolean values are inherently validated by the system.
        }
    }
}
