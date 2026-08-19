using System;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Tablu.Api.Middleware;
using Tablu.Application;
using Tablu.Infrastructure;
using Tablu.Infrastructure.Persistence;

namespace Tablu.Api
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            // Configure Serilog bootstrap
            var configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json")
                .AddEnvironmentVariables()
                .Build();

            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(configuration)
                .CreateLogger();

            try
            {
                Log.Information("Starting Tablu API host...");

                var builder = WebApplication.CreateBuilder(args);

                // Use Serilog
                builder.Host.UseSerilog((context, services, configuration) => configuration
                    .ReadFrom.Configuration(context.Configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext());

                // Add layers dependency injection
                builder.Services.AddApplicationServices();
                builder.Services.AddInfrastructureServices(builder.Configuration);

                // Add CORS
                builder.Services.AddCors(options =>
                {
                    options.AddPolicy("CorsPolicy", policy =>
                    {
                        policy.AllowAnyHeader()
                              .AllowAnyMethod()
                              .AllowAnyOrigin();
                    });
                });

                // Add controllers
                builder.Services.AddControllers();

                // Add API Versioning
                builder.Services.AddApiVersioning(options =>
                {
                    options.DefaultApiVersion = new ApiVersion(1, 0);
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.ReportApiVersions = true;
                })
                .AddMvc()
                .AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.SubstituteApiVersionInUrl = true;
                });

                // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
                builder.Services.AddEndpointsApiExplorer();
                builder.Services.AddSwaggerGen(options =>
                {
                    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
                    {
                        Title = "Tablu API",
                        Version = "v1",
                        Description = "Multi-Tenant Restaurant SaaS API foundation"
                    });
                });

                // Add health checks
                builder.Services.AddHealthChecks()
                    .AddDbContextCheck<ApplicationDbContext>();

                var app = builder.Build();

                // Database migration and connection verification at startup in development
                if (app.Environment.IsDevelopment())
                {
                    app.UseDeveloperExceptionPage();

                    using (var scope = app.Services.CreateScope())
                    {
                        var initializer = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitializer>();
                        try
                        {
                            await initializer.InitializeAsync();
                        }
                        catch (Exception ex)
                        {
                            Log.Error(ex, "An error occurred during database migration on startup.");
                        }
                    }
                }

                // Middleware pipeline
                app.UseMiddleware<ExceptionHandlingMiddleware>();

                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Tablu API v1");
                });

                app.UseSerilogRequestLogging();

                app.UseCors("CorsPolicy");

                app.UseAuthorization();

                app.MapControllers();
                app.MapHealthChecks("/health");

                await app.RunAsync();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Host terminated unexpectedly");
            }
            finally
            {
                await Log.CloseAndFlushAsync();
            }
        }
    }
}
