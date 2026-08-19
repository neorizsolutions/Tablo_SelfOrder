using System;
using Tablu.Domain.Common;

namespace Tablu.Domain.Entities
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
