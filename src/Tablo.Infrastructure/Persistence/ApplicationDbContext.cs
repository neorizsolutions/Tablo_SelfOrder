using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Domain.Entities;

namespace Tablo.Infrastructure.Persistence
{
    public class ApplicationDbContext : DbContext, IApplicationDbContext, IDataProtectionKeyContext
    {
        private readonly ICurrentTenant _currentTenant;
        private readonly IEncryptionService _encryptionService;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            ICurrentTenant currentTenant,
            IEncryptionService encryptionService)
            : base(options)
        {
            _currentTenant = currentTenant;
            _encryptionService = encryptionService;
        }

        public DbSet<PlatformBusinessRecord> PlatformBusinessRecords => Set<PlatformBusinessRecord>();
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
        public DbSet<MenuItemModifier> MenuItemModifiers => Set<MenuItemModifier>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<StockReservation> StockReservations => Set<StockReservation>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<RestaurantModule> RestaurantModules => Set<RestaurantModule>();
        public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
        public DbSet<SubscriptionPlanModule> SubscriptionPlanModules => Set<SubscriptionPlanModule>();

        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

            // Apply Encryption to RestaurantSettings Secrets
            modelBuilder.Entity<RestaurantSettings>()
                .Property(s => s.PaymentApiKey)
                .HasConversion(
                    v => _encryptionService.Encrypt(v),
                    v => _encryptionService.Decrypt(v)
                );

            modelBuilder.Entity<RestaurantSettings>()
                .Property(s => s.PaymentApiSecret)
                .HasConversion(
                    v => _encryptionService.Encrypt(v),
                    v => _encryptionService.Decrypt(v)
                );

            modelBuilder.Entity<RestaurantSettings>()
                .Property(s => s.PaymentWebhookSecret)
                .HasConversion(
                    v => _encryptionService.Encrypt(v),
                    v => _encryptionService.Decrypt(v)
                );

            modelBuilder.Entity<PlatformBusinessRecord>().HasIndex(x => new { x.Kind, x.RestaurantId, x.Reference }).IsUnique();
            modelBuilder.Entity<PlatformBusinessRecord>().Property(x => x.Amount).HasPrecision(12, 2);
            modelBuilder.Entity<Restaurant>().Property(x => x.AnnualSubscriptionAmount).HasPrecision(12, 2);
            modelBuilder.Entity<PlatformBusinessRecord>().HasOne(x => x.Restaurant).WithMany()
                .HasForeignKey(x => x.RestaurantId).OnDelete(DeleteBehavior.Restrict);
            base.OnModelCreating(modelBuilder);

            // Configure AuditLog
            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.HasIndex(e => e.TimestampUtc);
                entity.HasIndex(e => e.RestaurantId);
                entity.HasIndex(e => e.ActorUserId);
                entity.HasIndex(e => e.Action);
                entity.Property(e => e.CorrelationId).HasMaxLength(100);
            });

            // Apply global query filters for tenant isolation using context instance references.
            // When IsTenantSet is false (e.g., unauthenticated public endpoints or Platform Admin),
            // filters are bypassed. Services are responsible for scoping queries appropriately.
            // Platform Admin service methods use IgnoreQueryFilters() for intentional cross-tenant access.
            modelBuilder.Entity<Employee>().HasQueryFilter(e => !_currentTenant.IsTenantSet || e.RestaurantId == _currentTenant.Id);
            
            // Roles can be global (RestaurantId == null) or tenant-specific
            modelBuilder.Entity<Role>().HasQueryFilter(r => !_currentTenant.IsTenantSet || r.RestaurantId == null || r.RestaurantId == _currentTenant.Id);
            
            modelBuilder.Entity<RefreshToken>().HasQueryFilter(rt => !_currentTenant.IsTenantSet || rt.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<RestaurantSettings>().HasQueryFilter(s => !_currentTenant.IsTenantSet || s.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<RestaurantTable>().HasQueryFilter(t => !_currentTenant.IsTenantSet || t.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<MenuCategory>().HasQueryFilter(c => !_currentTenant.IsTenantSet || c.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<MenuItem>().HasQueryFilter(i => !_currentTenant.IsTenantSet || i.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<MenuItemModifier>().HasQueryFilter(m => !_currentTenant.IsTenantSet || m.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<Order>().HasQueryFilter(o => !_currentTenant.IsTenantSet || o.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<OrderItem>().HasQueryFilter(oi => !_currentTenant.IsTenantSet || oi.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<Payment>().HasQueryFilter(p => !_currentTenant.IsTenantSet || p.RestaurantId == _currentTenant.Id);
            modelBuilder.Entity<RestaurantModule>().HasQueryFilter(m => !_currentTenant.IsTenantSet || m.RestaurantId == _currentTenant.Id);
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return base.SaveChangesAsync(cancellationToken);
        }
    }
}
