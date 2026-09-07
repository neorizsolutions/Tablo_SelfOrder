namespace Tablo.Application.Restaurants
{
    public record UpdateRestaurantSettingsRequest(
        string Currency,
        string Timezone,
        bool OrderingEnabled,
        bool TaxEnabled,
        decimal TaxRate,
        bool ServiceChargeEnabled,
        decimal ServiceChargeRate,
        // Payment credentials — optional. Leave null/empty to preserve existing encrypted values.
        // These are write-only: the API never returns them in plain text.
        string? PaymentProvider = null,
        string? PaymentApiKey = null,
        string? PaymentApiSecret = null,
        string? PaymentWebhookSecret = null
    );
}
