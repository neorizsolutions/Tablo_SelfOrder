using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablu.Domain.Entities;

namespace Tablu.Application.Common.Interfaces
{
    public interface IApplicationDbContext
    {
        DbSet<Restaurant> Restaurants { get; }
        DbSet<Employee> Employees { get; }
        DbSet<Role> Roles { get; }
        DbSet<Permission> Permissions { get; }
        DbSet<RolePermission> RolePermissions { get; }
        DbSet<RefreshToken> RefreshTokens { get; }
        DbSet<RestaurantSettings> RestaurantSettings { get; }
        DbSet<RestaurantTable> RestaurantTables { get; }
        DbSet<MenuCategory> MenuCategories { get; }
        DbSet<MenuItem> MenuItems { get; }
        DbSet<Order> Orders { get; }
        DbSet<OrderItem> OrderItems { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
