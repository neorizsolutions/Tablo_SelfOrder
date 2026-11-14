using System;
using Tablo.Domain.Common;
using Tablo.Domain.Enums;

namespace Tablo.Domain.Entities
{
    public class RestaurantModule : BaseEntity
    {
        public Guid RestaurantId { get; set; }
        public Restaurant Restaurant { get; set; } = null!;

        public string ModuleKey { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;
        public ModuleOverrideState OverrideState { get; set; } = ModuleOverrideState.Default;
    }
}
