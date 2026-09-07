using System;
using System.Collections.Generic;
using Tablo.Domain.Common;

namespace Tablo.Domain.Entities
{
    public class Role : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public Guid? RestaurantId { get; set; }
        public Restaurant? Restaurant { get; set; }
        
        // Navigation properties
        public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    }
}
