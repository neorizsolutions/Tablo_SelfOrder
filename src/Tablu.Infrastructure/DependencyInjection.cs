using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tablu.Application.Common.Interfaces;
using Tablu.Application.Common.Settings;
using Tablu.Infrastructure.Persistence;
using Tablu.Infrastructure.Security;
using Tablu.Infrastructure.Services;

namespace Tablu.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(connectionString,
                    builder => builder.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

            services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());
            services.AddScoped<ApplicationDbContextInitializer>();
            services.AddTransient<IDateTime, DateTimeService>();

            // Register security and context services
            services.AddScoped<IPasswordHasher, PasswordHasher>();
            services.AddScoped<ICurrentTenant, CurrentTenant>();
            services.AddScoped<ICurrentUser, CurrentUser>();
            services.AddTransient<IJwtTokenGenerator, JwtTokenGenerator>();

            // Register dynamic permission authorization policies
            services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
            services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

            return services;
        }
    }
}
