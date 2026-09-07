using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Tablo.Domain.Entities;
using Tablo.Application.Common.Interfaces;

namespace Tablo.Infrastructure.Persistence
{
    public class ApplicationDbContextInitializer
    {
        private readonly ILogger<ApplicationDbContextInitializer> _logger;
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher _passwordHasher;

        public ApplicationDbContextInitializer(ILogger<ApplicationDbContextInitializer> logger, ApplicationDbContext context, IPasswordHasher passwordHasher)
        {
            _logger = logger;
            _context = context;
            _passwordHasher = passwordHasher;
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
                    "order.view", "order.accept",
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
                        "order.view", "order.accept",
                        "menu.view", "menu.create", "menu.update", "menu.delete",
                        "table.view", "table.create", "table.update", "table.delete",
                        "employee.view", "employee.create",
                        "reports.view"
                    }),
                    ("Waiter", new[] { "order.view", "menu.view", "table.view" })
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

                // Seed Default Super Admin
                var platformAdminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "PlatformAdmin" && r.RestaurantId == null);
                if (platformAdminRole != null)
                {
                    var existingAdmin = await _context.Employees.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Email == "admin@tablo.com");
                    if (existingAdmin == null)
                    {
                        var superAdmin = new Employee
                        {
                            Username = "Platform Admin",
                            Email = "admin@tablo.com",
                            PasswordHash = _passwordHasher.HashPassword("Admin123!"),
                            RestaurantId = null,
                            RoleId = platformAdminRole.Id,
                            IsActive = true
                        };
                        await _context.Employees.AddAsync(superAdmin);
                        await _context.SaveChangesAsync();
                    }
                }

                // Seed Demo Restaurant & Menu
                var demoRestaurant = await _context.Restaurants.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Name == "Tablo Demo Café");
                if (demoRestaurant == null)
                {
                    demoRestaurant = new Restaurant
                    {
                        Id = Guid.NewGuid(),
                        Name = "Tablo Demo Café",
                        Address = "Kochi, Kerala",
                        Phone = "9876543210",
                        Logo = null,
                        IsActive = true,
                        QrToken = Guid.NewGuid().ToString("N")
                    };
                    await _context.Restaurants.AddAsync(demoRestaurant);
                    await _context.SaveChangesAsync();

                    // Seed RestaurantSettings for the demo café (required by GetSettingsAsync)
                    var demoSettings = new RestaurantSettings
                    {
                        RestaurantId = demoRestaurant.Id,
                        Currency = "INR",
                        Timezone = "Asia/Kolkata",
                        OrderingEnabled = true,
                        TaxEnabled = true,
                        TaxRate = 5.00m,
                        ServiceChargeEnabled = false,
                        ServiceChargeRate = 0.00m,
                        PaymentProvider = null,
                        PaymentApiKey = null,
                        PaymentApiSecret = null,
                        PaymentWebhookSecret = null
                    };
                    await _context.RestaurantSettings.AddAsync(demoSettings);
                    await _context.SaveChangesAsync();

                    var ownerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "RestaurantOwner" && r.RestaurantId == null);
                    if (ownerRole != null)
                    {
                        var owner = new Employee
                        {
                            Username = "Demo Owner",
                            Email = "owner@tablodemo.com",
                            PasswordHash = _passwordHasher.HashPassword("Owner123!"),
                            RestaurantId = demoRestaurant.Id,
                            RoleId = ownerRole.Id,
                            IsActive = true
                        };
                        await _context.Employees.AddAsync(owner);
                        await _context.SaveChangesAsync();
                    }

                    // Demo Menu
                    var catBeverages = new MenuCategory { RestaurantId = demoRestaurant.Id, Name = "Hot Beverages", Description = "", DisplayOrder = 1, IsActive = true };
                    var catSnacks = new MenuCategory { RestaurantId = demoRestaurant.Id, Name = "Snacks", Description = "", DisplayOrder = 2, IsActive = true };
                    var catMain = new MenuCategory { RestaurantId = demoRestaurant.Id, Name = "Main Items", Description = "", DisplayOrder = 3, IsActive = true };
                    var catFresh = new MenuCategory { RestaurantId = demoRestaurant.Id, Name = "Fresh Drinks", Description = "", DisplayOrder = 4, IsActive = true };
                    
                    await _context.MenuCategories.AddRangeAsync(catBeverages, catSnacks, catMain, catFresh);
                    await _context.SaveChangesAsync();

                    // Items & Modifiers
                    var tea = new MenuItem { RestaurantId = demoRestaurant.Id, MenuCategoryId = catBeverages.Id, Name = "Tea", Description = "", Price = 20m, IsAvailable = true };
                    var coffee = new MenuItem { RestaurantId = demoRestaurant.Id, MenuCategoryId = catBeverages.Id, Name = "Coffee", Description = "", Price = 40m, IsAvailable = true };
                    var cappuccino = new MenuItem { RestaurantId = demoRestaurant.Id, MenuCategoryId = catBeverages.Id, Name = "Cappuccino", Description = "", Price = 80m, IsAvailable = true };
                    
                    var vegSandwich = new MenuItem { RestaurantId = demoRestaurant.Id, MenuCategoryId = catSnacks.Id, Name = "Veg Sandwich", Description = "", Price = 90m, IsAvailable = true };
                    var chickenSandwich = new MenuItem { RestaurantId = demoRestaurant.Id, MenuCategoryId = catSnacks.Id, Name = "Chicken Sandwich", Description = "", Price = 120m, IsAvailable = true };
                    var fries = new MenuItem { RestaurantId = demoRestaurant.Id, MenuCategoryId = catSnacks.Id, Name = "French Fries", Description = "", Price = 100m, IsAvailable = true };

                    var shawarma = new MenuItem { RestaurantId = demoRestaurant.Id, MenuCategoryId = catMain.Id, Name = "Chicken Shawarma", Description = "", Price = 150m, IsAvailable = true };
                    var chickenBurger = new MenuItem { RestaurantId = demoRestaurant.Id, MenuCategoryId = catMain.Id, Name = "Chicken Burger", Description = "", Price = 180m, IsAvailable = true };
                    var vegBurger = new MenuItem { RestaurantId = demoRestaurant.Id, MenuCategoryId = catMain.Id, Name = "Veg Burger", Description = "", Price = 140m, IsAvailable = true };

                    var freshLime = new MenuItem { RestaurantId = demoRestaurant.Id, MenuCategoryId = catFresh.Id, Name = "Fresh Lime", Description = "", Price = 60m, IsAvailable = true };
                    var mangoJuice = new MenuItem { RestaurantId = demoRestaurant.Id, MenuCategoryId = catFresh.Id, Name = "Mango Juice", Description = "", Price = 100m, IsAvailable = true };
                    var water = new MenuItem { RestaurantId = demoRestaurant.Id, MenuCategoryId = catFresh.Id, Name = "Water", Description = "", Price = 20m, IsAvailable = true };

                    await _context.MenuItems.AddRangeAsync(tea, coffee, cappuccino, vegSandwich, chickenSandwich, fries, shawarma, chickenBurger, vegBurger, freshLime, mangoJuice, water);
                    await _context.SaveChangesAsync();

                    // Link Modifiers
                    await _context.MenuItemModifiers.AddRangeAsync(
                        new MenuItemModifier { RestaurantId = demoRestaurant.Id, MenuItemId = coffee.Id, Name = "Extra Strong", Price = 10m },
                        new MenuItemModifier { RestaurantId = demoRestaurant.Id, MenuItemId = coffee.Id, Name = "Extra Milk", Price = 10m },
                        new MenuItemModifier { RestaurantId = demoRestaurant.Id, MenuItemId = coffee.Id, Name = "No Sugar", Price = 0m, IsActive = false },
                        new MenuItemModifier { RestaurantId = demoRestaurant.Id, MenuItemId = chickenBurger.Id, Name = "Extra Cheese", Price = 30m },
                        new MenuItemModifier { RestaurantId = demoRestaurant.Id, MenuItemId = chickenBurger.Id, Name = "Extra Egg", Price = 20m },
                        new MenuItemModifier { RestaurantId = demoRestaurant.Id, MenuItemId = vegBurger.Id, Name = "Extra Cheese", Price = 30m },
                        new MenuItemModifier { RestaurantId = demoRestaurant.Id, MenuItemId = shawarma.Id, Name = "Extra Chicken", Price = 50m },
                        new MenuItemModifier { RestaurantId = demoRestaurant.Id, MenuItemId = shawarma.Id, Name = "Extra Sauce", Price = 10m }
                    );
                    await _context.SaveChangesAsync();
                }
                else
                {
                    // Patch: restaurant already exists — ensure it has settings (idempotent backfill)
                    var existingSettings = await _context.RestaurantSettings
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(s => s.RestaurantId == demoRestaurant.Id);

                    if (existingSettings == null)
                    {
                        var backfillSettings = new RestaurantSettings
                        {
                            RestaurantId = demoRestaurant.Id,
                            Currency = "INR",
                            Timezone = "Asia/Kolkata",
                            OrderingEnabled = true,
                            TaxEnabled = true,
                            TaxRate = 5.00m,
                            ServiceChargeEnabled = false,
                            ServiceChargeRate = 0.00m,
                            PaymentProvider = null,
                            PaymentApiKey = null,
                            PaymentApiSecret = null,
                            PaymentWebhookSecret = null
                        };
                        await _context.RestaurantSettings.AddAsync(backfillSettings);
                        await _context.SaveChangesAsync();
                    }
                    
                    // Patch: ensure existing restaurant has a QrToken
                    if (string.IsNullOrEmpty(demoRestaurant.QrToken))
                    {
                        demoRestaurant.QrToken = Guid.NewGuid().ToString("N");
                        _context.Restaurants.Update(demoRestaurant);
                        await _context.SaveChangesAsync();
                    }
                }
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
