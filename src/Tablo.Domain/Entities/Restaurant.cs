using System;
using System.Collections.Generic;
using Tablo.Domain.Common;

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
        
        // Navigation properties
        public RestaurantSettings? Settings { get; set; }
        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
        public ICollection<Role> Roles { get; set; } = new List<Role>();
    }
}
