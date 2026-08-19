using System;

namespace Tablu.Application.Restaurants
{
    public record RestaurantSettingsResponse(
        Guid Id,
        Guid RestaurantId,
        string Currency,
        string Timezone,
        bool OrderingEnabled,
        bool TaxEnabled,
        decimal TaxRate,
        bool ServiceChargeEnabled,
        decimal ServiceChargeRate
    );
}
