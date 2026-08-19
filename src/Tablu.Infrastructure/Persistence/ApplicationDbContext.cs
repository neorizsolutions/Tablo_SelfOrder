using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablu.Application.Common.Interfaces;
using Tablu.Domain.Entities;

namespace Tablu.Infrastructure.Persistence
{
    public class ApplicationDbContext : DbContext, IApplicationDbContext
    {
        private readonly ICurrentTenant _currentTenant;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            ICurrentTenant currentTenant)
            : base(options)
        {
            _currentTenant = currentTenant;
        }

        public DbSet<Restaurant> Restaurants => Set<Restaurant>();
        public DbSet<Employee> Employees => Set<Employee>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<Permission> Permissions => Set<Permission>();
        public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<RestaurantSettings> RestaurantSettings => Set<RestaurantSettings>();
        public DbSet<RestaurantTable> RestaurantTables => Set<RestaurantTable>();
        public DbSet<MenuCategory> MenuCategories => Set<MenuCategory>();
        public DbSet<MenuItem> MenuItems => Set<MenuItem>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
            base.OnModelCreating(modelBuilder);

            // Apply global query filters for tenant isolation using context instance references
            modelBuilder.Entity<Employee>().HasQueryFilter(e => !_currentTenant.IsTenantSet || e.RestaurantId == _currentTenant.Id);
            
            // Roles can be global (RestaurantId == null) or tenant-specific
            modelBuilder.Entity<Role>().HasQueryFilter(r => !_currentTenant.IsTenantSet || r.RestaurantId == null || r.RestaurantId == _currentTenant.Id);
            
            modelBuilder.Entity<RefreshToken>().HasQueryFilter(rt => !_currentTenant.IsTenantSet || rt.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<RestaurantSettings>().HasQueryFilter(s => !_currentTenant.IsTenantSet || s.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<RestaurantTable>().HasQueryFilter(t => !_currentTenant.IsTenantSet || t.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<MenuCategory>().HasQueryFilter(c => !_currentTenant.IsTenantSet || c.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<MenuItem>().HasQueryFilter(i => !_currentTenant.IsTenantSet || i.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<Order>().HasQueryFilter(o => !_currentTenant.IsTenantSet || o.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<OrderItem>().HasQueryFilter(oi => !_currentTenant.IsTenantSet || oi.RestaurantId == _currentTenant.Id);
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return base.SaveChangesAsync(cancellationToken);
        }
    }
}
