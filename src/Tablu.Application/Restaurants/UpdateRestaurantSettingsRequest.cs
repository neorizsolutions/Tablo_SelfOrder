namespace Tablu.Application.Restaurants
{
    public record UpdateRestaurantSettingsRequest(
        string Currency,
        string Timezone,
        bool OrderingEnabled,
        bool TaxEnabled,
        decimal TaxRate,
        bool ServiceChargeEnabled,
        decimal ServiceChargeRate
    );
}
