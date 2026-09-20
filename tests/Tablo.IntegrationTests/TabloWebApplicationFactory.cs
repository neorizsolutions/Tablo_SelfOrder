using System;
using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tablo.Api;
using Tablo.Infrastructure.Persistence;
using Tablo.Application.Payments;
using Tablo.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace Tablo.IntegrationTests
{
    /// <summary>
    /// Custom WebApplicationFactory that overrides the database connection to point to the isolated PostgreSQL 'tablo_test' database.
    /// Ensures that migrations are run automatically against 'tablo_test' before tests execute.
    /// </summary>
    public class TabloWebApplicationFactory : WebApplicationFactory<Program>
    {
        private static readonly object _migrationLock = new object();
        private static bool _dbInitialized = false;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    { "JwtSettings:Secret", "IntegrationTestSuperSecretKey1234567890!" }
                });
            });

            builder.ConfigureServices(services =>
            {
                // Remove the existing Npgsql DbContext registration
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<ApplicationDbContext>();

                // Register DbContext pointing to isolated PostgreSQL tablo_test database
                var connectionString = "Host=localhost;Database=tablo_test;Username=postgres;Password=postgres";
                services.AddDbContext<ApplicationDbContext>(options =>
                {
                    options.UseNpgsql(connectionString,
                        b => b.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName));
                });

                // Re-register IApplicationDbContext
                services.RemoveAll<Tablo.Application.Common.Interfaces.IApplicationDbContext>();
                services.AddScoped<Tablo.Application.Common.Interfaces.IApplicationDbContext>(
                    sp => sp.GetRequiredService<ApplicationDbContext>());

                // Build service provider and apply EF migrations to tablo_test
                
                // Replace Payment Provider
                services.RemoveAll<IPaymentProviderFactory>();
                services.AddScoped<IPaymentProviderFactory, IntegrationTestPaymentProviderFactory>();

                var sp = services.BuildServiceProvider();
                using var scope = sp.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                // Safely migrate the database exactly once
                lock (_migrationLock)
                {
                    if (!_dbInitialized)
                    {
                        db.Database.EnsureDeleted();
                        db.Database.Migrate();

                        // Seed default permissions and roles
                        var initializer = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitializer>();
                        initializer.SeedAsync().GetAwaiter().GetResult();
                        initializer.SeedDemoDataAsync().GetAwaiter().GetResult();
                        _dbInitialized = true;
                    }
                }
            });
        }
    }

    public class IntegrationTestPaymentProviderFactory : IPaymentProviderFactory
    {
        public IPaymentProvider GetProvider(string gatewayName)
        {
            return new IntegrationTestPaymentProvider();
        }
    }

    public class IntegrationTestPaymentProvider : IPaymentProvider
    {
        public string GatewayName => "Razorpay";

        public Task<PaymentIntentResponse> CreatePaymentIntentAsync(Order order, RestaurantSettings settings, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new PaymentIntentResponse(
                OrderId: order.Id,
                TransactionId: $"pi_test_{Guid.NewGuid()}",
                Amount: order.Total,
                Currency: settings.Currency,
                Gateway: "Razorpay",
                Status: "Pending")
            {
                PublicKey = "pk_test_123"
            });
        }

        public Task<WebhookEventResult> ParseWebhookEventAsync(string payload)
        {
            var txnId = "pi_test_123";
            try
            {
                var doc = JsonDocument.Parse(payload);
                if (doc.RootElement.TryGetProperty("TransactionId", out var element) || 
                    doc.RootElement.TryGetProperty("transactionId", out element))
                {
                    txnId = element.GetString() ?? txnId;
                }
            }
            catch { }
            return Task.FromResult(new WebhookEventResult(true, txnId, "succeeded"));
        }

        public Task<bool> ValidateWebhookSignatureAsync(string payload, IDictionary<string, string> headers, string secret)
        {
            return Task.FromResult(true);
        }

        /// <summary>
        /// Integration test stub — always returns true so tests can exercise the /verify endpoint
        /// without real Razorpay credentials. Uses the test key format to identify test mode.
        /// </summary>
        public Task<bool> VerifyPaymentSignatureAsync(string gatewayOrderId, string gatewayPaymentId, string signature, string apiSecret)
        {
            // Accept any signature in test mode; real verification requires actual Razorpay credentials
            return Task.FromResult(true);
        }
    }
}
