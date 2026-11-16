using System;
using System.Collections.Generic;
using Tablo.Domain.Common;
using Tablo.Domain.Enums;

namespace Tablo.Domain.Entities
{
    public class Restaurant : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? Phone { get; set; }
        public string? Logo { get; set; }
        public string QrToken { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public AccessStatus AccessStatus { get; set; } = AccessStatus.Active;

        // Subscription & Plan
        public Guid? PlanId { get; set; }
        public SubscriptionPlan? Plan { get; set; }
        public DateTime? SubscriptionStartUtc { get; set; }
        public DateTime? SubscriptionEndUtc { get; set; }
        public decimal? AnnualSubscriptionAmount { get; set; }
        public bool CustomMenuThemeEnabled { get; set; }
        public string MenuPrimaryColor { get; set; } = "#008a3b";
        public string MenuAccentColor { get; set; } = "#006b2e";
        
        // Navigation properties
        public RestaurantSettings? Settings { get; set; }
        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
        public ICollection<Role> Roles { get; set; } = new List<Role>();
        public ICollection<RestaurantModule> Modules { get; set; } = new List<RestaurantModule>();
    }
}
