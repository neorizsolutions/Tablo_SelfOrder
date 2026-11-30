using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablo.Domain.Entities;

namespace Tablo.Application.Common.Interfaces
{
    public interface IApplicationDbContext
    {
        DbSet<SupportMessage> SupportMessages { get; }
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
        DbSet<MenuItemModifier> MenuItemModifiers { get; }
        DbSet<Order> Orders { get; }
        DbSet<OrderItem> OrderItems { get; }
        DbSet<Payment> Payments { get; }
        DbSet<StockReservation> StockReservations { get; }
        DbSet<AuditLog> AuditLogs { get; }
        DbSet<RestaurantModule> RestaurantModules { get; }
        DbSet<SubscriptionPlan> SubscriptionPlans { get; }
        DbSet<SubscriptionPlanModule> SubscriptionPlanModules { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
