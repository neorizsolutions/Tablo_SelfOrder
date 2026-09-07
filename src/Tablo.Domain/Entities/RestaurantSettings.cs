using System;
using Tablo.Domain.Common;

namespace Tablo.Domain.Entities
{
    public class RestaurantSettings : BaseEntity
    {
        public string Currency { get; set; } = "INR";
        public string Timezone { get; set; } = "UTC";
        public bool OrderingEnabled { get; set; } = true;
        public bool TaxEnabled { get; set; } = false;
        public decimal TaxRate { get; set; } = 0.00m;
        public bool ServiceChargeEnabled { get; set; } = false;
        public decimal ServiceChargeRate { get; set; } = 0.00m;

        public string? PaymentProvider { get; set; }
        public string? PaymentApiKey { get; set; }
        public string? PaymentApiSecret { get; set; }
        public string? PaymentWebhookSecret { get; set; }

        public Guid RestaurantId { get; set; }
        public Restaurant Restaurant { get; set; } = null!;
    }
}
