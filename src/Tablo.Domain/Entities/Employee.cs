using System;
using System.Collections.Generic;
using Tablo.Domain.Common;

namespace Tablo.Domain.Entities
{
    public class Employee : BaseEntity
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        
        public Guid? RestaurantId { get; set; }
        public Restaurant? Restaurant { get; set; }
        
        public Guid RoleId { get; set; }
        public Role Role { get; set; } = null!;
        
        // Navigation properties
        public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    }
}
