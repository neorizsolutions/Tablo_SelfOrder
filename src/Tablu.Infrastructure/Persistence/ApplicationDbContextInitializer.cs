using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Tablu.Domain.Entities;

namespace Tablu.Infrastructure.Persistence
{
    public class ApplicationDbContextInitializer
    {
        private readonly ILogger<ApplicationDbContextInitializer> _logger;
        private readonly ApplicationDbContext _context;

        public ApplicationDbContextInitializer(ILogger<ApplicationDbContextInitializer> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task InitializeAsync()
        {
            try
            {
                if (_context.Database.IsNpgsql())
                {
                    await _context.Database.MigrateAsync();
                }

                await SeedAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while initializing the database.");
                throw;
            }
        }

        public async Task SeedAsync()
        {
            try
            {
                // Seed Permissions
                var permissions = new[]
                {
                    "order.view", "order.accept", "order.prepare", "order.ready", "order.serve",
                    "menu.view", "menu.create", "menu.update", "menu.delete",
                    "table.view", "table.create", "table.update", "table.delete",
                    "employee.view", "employee.create", "employee.update", "employee.delete",
                    "reports.view", "settings.manage"
                };

                var dbPermissions = await _context.Permissions.ToListAsync();
                var newPermissions = permissions
                    .Where(p => !dbPermissions.Any(dbp => dbp.Name == p))
                    .Select(p => new Permission { Name = p })
                    .ToList();

                if (newPermissions.Any())
                {
                    await _context.Permissions.AddRangeAsync(newPermissions);
                    await _context.SaveChangesAsync();
                    dbPermissions = await _context.Permissions.ToListAsync();
                }

                // Seed Default Roles (RestaurantId = null for system default templates)
                var defaultRoles = new[]
                {
                    ("PlatformAdmin", permissions),
                    ("RestaurantOwner", permissions),
                    ("Manager", new[] {
                        "order.view", "order.accept", "order.prepare", "order.ready", "order.serve",
                        "menu.view", "menu.create", "menu.update", "menu.delete",
                        "table.view", "table.create", "table.update", "table.delete",
                        "employee.view", "employee.create",
                        "reports.view"
                    }),
                    ("Kitchen", new[] { "order.view", "order.accept", "order.prepare", "order.ready" }),
                    ("Waiter", new[] { "order.view", "order.serve", "menu.view", "table.view" })
                };

                var dbRoles = await _context.Roles
                    .Include(r => r.RolePermissions)
                    .Where(r => r.RestaurantId == null)
                    .ToListAsync();

                foreach (var (roleName, rolePerms) in defaultRoles)
                {
                    var role = dbRoles.FirstOrDefault(r => r.Name == roleName);
                    if (role == null)
                    {
                        role = new Role { Name = roleName, RestaurantId = null };
                        await _context.Roles.AddAsync(role);
                        await _context.SaveChangesAsync();
                    }

                    // Check and seed missing role-permission mappings
                    foreach (var permName in rolePerms)
                    {
                        var permission = dbPermissions.First(p => p.Name == permName);
                        if (!role.RolePermissions.Any(rp => rp.PermissionId == permission.Id))
                        {
                            await _context.RolePermissions.AddAsync(new RolePermission
                            {
                                RoleId = role.Id,
                                PermissionId = permission.Id
                            });
                        }
                    }
                }
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while seeding the database.");
                throw;
            }
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                return await _context.Database.CanConnectAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Database connection test failed.");
                return false;
            }
        }
    }
}
