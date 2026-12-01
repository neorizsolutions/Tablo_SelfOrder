using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Common.Settings;
using Tablo.Application.Payments;
using Tablo.Infrastructure.Persistence;
using Tablo.Infrastructure.Security;
using Tablo.Infrastructure.Services;
using Tablo.Infrastructure.Services.Payments;

namespace Tablo.Infrastructure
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
            services.AddScoped<IRestaurantEntitlementService, RestaurantEntitlementService>();

            // Add Data Protection and Encryption
            var dataProtectionBuilder = services.AddDataProtection()
                .PersistKeysToDbContext<ApplicationDbContext>();

            services.AddScoped<IEncryptionService, DataProtectionEncryptionService>();

            // Register Payment Providers

            services.AddScoped<IPaymentProvider, RazorpayPaymentProvider>();
            services.AddScoped<IPaymentProviderFactory, PaymentProviderFactory>();

            // Register PDF Service
            services.AddScoped<IReceiptService, PdfReceiptService>();

            // Register Storage Service
            var storageProvider = configuration["Storage:Provider"];
            if (string.Equals(storageProvider, "Local", System.StringComparison.OrdinalIgnoreCase))
            {
                services.AddScoped<IStorageService, Tablo.Infrastructure.Services.Storage.LocalStorageService>();
            }
            else
            {
                services.AddScoped<IStorageService, Tablo.Infrastructure.Services.Storage.S3StorageService>();
            }

            // Register dynamic permission authorization policies
            services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
            services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

            services.Configure<Tablo.Application.Support.SupportEmailSettings>(settings =>
            {
                settings.Enabled = bool.TryParse(configuration["SUPPORT_EMAIL_ENABLED"], out var enabled) && enabled;
                settings.ApiKey = configuration["RESEND_API_KEY"] ?? "";
                settings.FromEmail = configuration["FROM_EMAIL"] ?? settings.FromEmail;
                settings.ToEmail = configuration["TO_EMAIL"] ?? settings.ToEmail;
                settings.InboxUrl = configuration["SUPPORT_INBOX_URL"] ?? settings.InboxUrl;
            });
            services.AddHttpClient<Tablo.Application.Support.ISupportEmailSender, ResendSupportEmailSender>(client => client.Timeout = TimeSpan.FromSeconds(15));
            services.AddScoped<SupportEmailDispatcher>();
            services.AddHostedService<SupportEmailWorker>();

            // Register Background Services
            services.AddHostedService<ReservationCleanupService>();

            // Add Memory Cache for S3 Presigned URLs and other caching needs
            services.AddMemoryCache();
            
            services.AddScoped<Tablo.Application.PlatformAdmin.IExceptionLogService, Tablo.Infrastructure.Services.Logging.AwsCloudWatchExceptionLogService>();

            return services;
        }
    }
}
