using System;
using AWS.Logger.SeriLog;
using Microsoft.EntityFrameworkCore;
using System.Text;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Tablo.Api.Hubs;
using Tablo.Api.Middleware;
using Tablo.Api.Services;
using Tablo.Application;
using Tablo.Application.Common.Settings;
using Tablo.Infrastructure;
using Tablo.Infrastructure.Persistence;

namespace Tablo.Api
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            // Configure Serilog bootstrap
            // Load .env and .env.local into Environment Variables
            var envFiles = new[] { "../../.env", "../.env", ".env", "../../.env.local", "../.env.local", ".env.local" };
            foreach (var file in envFiles)
            {
                if (System.IO.File.Exists(file))
                {
                    foreach (var line in System.IO.File.ReadAllLines(file))
                    {
                        var parts = line.Split('=', 2, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length == 2 && !line.TrimStart().StartsWith("#"))
                        {
                            Environment.SetEnvironmentVariable(parts[0].Trim(), parts[1].Trim());
                        }
                    }
                }
            }

            var configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json")
                .AddEnvironmentVariables()
                .Build();

            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(configuration)
                .CreateLogger();

            try
            {
                Log.Information("Starting Tablo API host...");

                var builder = WebApplication.CreateBuilder(args);

                // Use Serilog
                builder.Host.UseSerilog((context, services, loggerConfiguration) =>
                {
                    loggerConfiguration
                        .ReadFrom.Configuration(context.Configuration)
                        .ReadFrom.Services(services)
                        .Enrich.FromLogContext();

                    var writerAccessKey = context.Configuration["AWS_LOG_WRITER_ACCESS_KEY_ID"];
                    var writerSecretKey = context.Configuration["AWS_LOG_WRITER_SECRET_ACCESS_KEY"];
                    var region = context.Configuration["AWS__Region"] ?? "ap-south-1";

                    if (!string.IsNullOrEmpty(writerAccessKey) && !string.IsNullOrEmpty(writerSecretKey))
                    {
                        var awsConfig = new AWS.Logger.AWSLoggerConfig("/tablo/production/api")
                        {
                            Region = region,
                            Credentials = new Amazon.Runtime.BasicAWSCredentials(writerAccessKey, writerSecretKey)
                        };

                        loggerConfiguration.WriteTo.AWSSeriLog(awsConfig, textFormatter: new Serilog.Formatting.Json.JsonFormatter(renderMessage: true));
                    }
                });

                // Add layers dependency injection
                builder.Services.AddApplicationServices();
                builder.Services.AddInfrastructureServices(builder.Configuration);

                // Register SignalR and dependencies
                builder.Services.AddSignalR();
                builder.Services.AddTransient<Tablo.Application.Common.Interfaces.IInventoryNotifier, SignalRInventoryNotifier>();

                // Register HttpContextAccessor
                builder.Services.AddHttpContextAccessor();

                // Configure JWT authentication
                var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>() 
                                  ?? throw new InvalidOperationException("JwtSettings section is missing from configuration.");
                builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));

                builder.Services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSettings.Issuer,
                        ValidAudience = jwtSettings.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret)),
                        ClockSkew = TimeSpan.Zero
                    };
                });

                // Configure Forwarded Headers for Cloud Run
                builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options =>
                {
                    options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
                    options.KnownNetworks.Clear();
                    options.KnownProxies.Clear();
                });

                // Add CORS
                var allowedOrigins = builder.Configuration.GetValue<string>("AllowedOrigins")?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>();

                builder.Services.AddCors(options =>
                {
                    options.AddPolicy("CorsPolicy", policy =>
                    {
                        if (allowedOrigins.Length > 0)
                        {
                            policy.WithOrigins(allowedOrigins)
                                  .AllowAnyHeader()
                                  .AllowAnyMethod()
                                  .AllowCredentials();
                        }
                    });
                });

                // Add controllers
                builder.Services.AddControllers(options =>
                {
                    options.Filters.Add<Tablo.Api.Filters.ValidationFilterAttribute>();
                });

                builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
                {
                    options.SuppressModelStateInvalidFilter = true;
                });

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
                        Title = "Tablo API",
                        Version = "v1",
                        Description = "Multi-Tenant Restaurant SaaS API — Tablo"
                    });

                    // Add JWT Bearer Security Definition
                    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                    {
                        Name = "Authorization",
                        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
                        Scheme = "Bearer",
                        BearerFormat = "JWT",
                        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                        Description = "Enter 'Bearer' [space] and then your valid token in the text input below.\r\n\r\nExample: \"Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9\""
                    });

                    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
                    {
                        {
                            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                            {
                                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                                {
                                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                                    Id = "Bearer"
                                }
                            },
                            Array.Empty<string>()
                        }
                    });
                });

                // Add health checks
                builder.Services.AddHealthChecks()
                    .AddDbContextCheck<ApplicationDbContext>(tags: new[] { "ready" });

                // Add Rate Limiting
                builder.Services.AddRateLimiter(options =>
                {
                    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                    
                    options.AddPolicy("PublicEndpoint", context =>
                        RateLimitPartition.GetFixedWindowLimiter(
                            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                            factory: _ => new FixedWindowRateLimiterOptions
                            {
                                AutoReplenishment = true,
                                PermitLimit = 30,
                                QueueLimit = 0,
                                Window = TimeSpan.FromMinutes(1)
                            }));
                            
                    options.AddPolicy("AuthEndpoint", context =>
                        RateLimitPartition.GetFixedWindowLimiter(
                            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                            factory: _ => new FixedWindowRateLimiterOptions
                            {
                                AutoReplenishment = true,
                                PermitLimit = 50,
                                QueueLimit = 0,
                                Window = TimeSpan.FromMinutes(1)
                            }));
                            
                    options.AddPolicy("WebhookEndpoint", context =>
                        RateLimitPartition.GetFixedWindowLimiter(
                            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                            factory: _ => new FixedWindowRateLimiterOptions
                            {
                                AutoReplenishment = true,
                                PermitLimit = 100,
                                QueueLimit = 0,
                                Window = TimeSpan.FromMinutes(1)
                            }));
                });

                var app = builder.Build();

                // Intercept for CLI bootstrap
                if (args.Contains("--seed-admin"))
                {
                    Log.Information("Running production bootstrap for Platform Admin...");
                    using (var scope = app.Services.CreateScope())
                    {
                        var initializer = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitializer>();
                        
                        var adminEmail = builder.Configuration["Bootstrap:AdminEmail"];
                        var adminPassword = builder.Configuration["Bootstrap:AdminPassword"];
                        
                        if (string.IsNullOrEmpty(adminEmail) || string.IsNullOrEmpty(adminPassword))
                        {
                            Log.Fatal("Bootstrap failed: Bootstrap:AdminEmail and Bootstrap:AdminPassword configuration must be provided.");
                            return;
                        }

                        try
                        {
                            // Ensure DB is migrated
                            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                            if (dbContext.Database.IsNpgsql())
                            {
                                await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.LoadAsync(dbContext.Permissions); // Workaround to ensure type load
                                await dbContext.Database.MigrateAsync();
                            }

                            await initializer.SeedEssentialPlatformDataAsync();
                            await initializer.SeedPlatformAdminAsync(adminEmail, adminPassword);
                            Log.Information("Platform Admin bootstrap completed successfully.");
                        }
                        catch (Exception ex)
                        {
                            Log.Fatal(ex, "An error occurred during bootstrap.");
                            throw;
                        }
                    }
                    
                    return; // Exit application after seeding
                }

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
                else
                {
                    using (var scope = app.Services.CreateScope())
                    {
                        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                        if (dbContext.Database.IsNpgsql())
                        {
                            try
                            {
                                await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.LoadAsync(dbContext.Permissions);
                                await dbContext.Database.MigrateAsync();
                                Log.Information("Database migrations applied successfully in production.");
                            }
                            catch (Exception ex)
                            {
                                Log.Error(ex, "An error occurred during database migration on production startup.");
                            }
                        }
                    }
                }

                // Middleware pipeline
                app.UseForwardedHeaders();
                app.UseMiddleware<CorrelationIdMiddleware>();
                app.UseMiddleware<ExceptionHandlingMiddleware>();

                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Tablo API v1");
                });

                app.UseSerilogRequestLogging(options =>
                {
                    options.GetLevel = (httpContext, elapsed, ex) =>
                    {
                        if (ex != null || httpContext.Response.StatusCode > 499)
                        {
                            return Serilog.Events.LogEventLevel.Error;
                        }

                        var isHealthCheck = httpContext.Request.Path.StartsWithSegments("/health");
                        if (isHealthCheck)
                        {
                            return Serilog.Events.LogEventLevel.Verbose;
                        }

                        return Serilog.Events.LogEventLevel.Information;
                    };
                });

                app.UseCors("CorsPolicy");

                // Serve local storage files for development S3 simulator
                var storageProvider = builder.Configuration["Storage:Provider"];
                if (app.Environment.IsDevelopment() && string.Equals(storageProvider, "Local", StringComparison.OrdinalIgnoreCase))
                {
                    var localPathSetting = builder.Configuration["Storage:LocalPath"] ?? "uploads/s3-simulator";
                    var physicalPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "..", "..", localPathSetting));
                    
                    if (!System.IO.Directory.Exists(physicalPath))
                    {
                        System.IO.Directory.CreateDirectory(physicalPath);
                    }

                    app.UseStaticFiles(new StaticFileOptions
                    {
                        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(physicalPath),
                        RequestPath = "/local-s3"
                    });
                }

                app.UseRateLimiter();

                app.UseAuthentication();
                app.UseMiddleware<SupportAgentAccessMiddleware>();
                app.UseAuthorization();

                app.MapControllers();
                app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
                {
                    Predicate = _ => false,
                    ResponseWriter = async (context, report) =>
                    {
                        context.Response.ContentType = "application/json";
                        var response = new { status = report.Status.ToString() };
                        await context.Response.WriteAsJsonAsync(response);
                    }
                });

                app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
                {
                    Predicate = check => check.Tags.Contains("ready"),
                    ResponseWriter = async (context, report) =>
                    {
                        context.Response.ContentType = "application/json";
                        var response = new
                        {
                            status = report.Status.ToString(),
                            checks = report.Entries.Select(e => new
                            {
                                name = e.Key,
                                status = e.Value.Status.ToString()
                            })
                        };
                        await context.Response.WriteAsJsonAsync(response);
                    }
                });
                app.MapHub<InventoryHub>("/hubs/inventory");

                await app.RunAsync();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Host terminated unexpectedly");
                if (ex.GetType().Name != "HostAbortedException") 
                {
                    throw;
                }
            }
            finally
            {
                await Log.CloseAndFlushAsync();
            }
        }
    }
}
