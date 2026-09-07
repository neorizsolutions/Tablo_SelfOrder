using System;
using Tablo.Domain.Common;

namespace Tablo.Domain.Entities
{
    public class RestaurantTable : BaseEntity
    {
        public string TableNumber { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public string QrToken { get; set; } = string.Empty;

        public Guid RestaurantId { get; set; }
        public Restaurant Restaurant { get; set; } = null!;
    }
}
