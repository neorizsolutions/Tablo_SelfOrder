using System;
using System.Collections.Generic;

namespace Tablo.Application.Restaurants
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
        decimal ServiceChargeRate,
        string QrToken,
        // Payment info — indicates whether credentials have been configured.
        // Actual secrets are NEVER returned in the API response.
        bool PaymentConfigured = false,
        string? PaymentProvider = null,
        IReadOnlyList<string>? EnabledModules = null
    );
}
