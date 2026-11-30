using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.CounterBilling;
using Tablo.Application.DigitalMenu;
using Tablo.Application.PlatformAdmin;
using Tablo.Application.Services;

namespace Tablo.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

            services.AddScoped<Tablo.Application.Support.ISupportService, Tablo.Application.Support.SupportService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IRestaurantService, RestaurantService>();
            services.AddScoped<ITableService, TableService>();
            services.AddScoped<IMenuService, MenuService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IPaymentService, PaymentService>();

            services.AddScoped<IReportsService, ReportsService>();
            services.AddScoped<IPlatformAdminService, PlatformAdminService>();
            services.AddScoped<IAuditLogService, AuditLogService>();
            services.AddScoped<IDigitalMenuService, DigitalMenuService>();
            services.AddScoped<ICounterBillingService, CounterBillingService>();

            return services;
        }
    }
}
