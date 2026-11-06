using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tablo.Api.Common;
using Tablo.Api.Controllers.v1;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Orders;

namespace Tablo.Api.Filters
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class RequireRestaurantModuleAttribute : ActionFilterAttribute
    {
        private readonly string _moduleKey;

        public RequireRestaurantModuleAttribute(string moduleKey)
        {
            _moduleKey = moduleKey;
        }

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // Platform administrators have super-access and bypass restaurant module gating
            if (context.HttpContext.User.IsInRole("PlatformAdmin"))
            {
                await next();
                return;
            }

            var services = context.HttpContext.RequestServices;
            var entitlementService = services.GetService<IRestaurantEntitlementService>();
            var dbContext = services.GetService<IApplicationDbContext>();

            if (entitlementService != null && dbContext != null)
            {
                Guid? restaurantId = null;

                // 1. Check Authenticated Tenant context
                var currentTenant = services.GetService<ICurrentTenant>();
                if (currentTenant != null && currentTenant.IsTenantSet && currentTenant.Id.HasValue)
                {
                    restaurantId = currentTenant.Id.Value;
                }
                else
                {
                    // 2. Check Route parameter qrToken
                    if (context.RouteData.Values.TryGetValue("qrToken", out var qrTokenObj) && qrTokenObj is string qrToken && !string.IsNullOrWhiteSpace(qrToken))
                    {
                        restaurantId = await ResolveRestaurantIdByQrTokenAsync(dbContext, qrToken);
                    }
                    // 3. Check Route parameter publicOrderToken
                    else if (context.RouteData.Values.TryGetValue("publicOrderToken", out var tokenObj) && tokenObj is string orderToken && !string.IsNullOrWhiteSpace(orderToken))
                    {
                        var order = await dbContext.Orders
                            .IgnoreQueryFilters()
                            .AsNoTracking()
                            .FirstOrDefaultAsync(o => o.PublicOrderToken == orderToken);

                        if (order != null)
                        {
                            restaurantId = order.RestaurantId;
                        }
                    }

                    // 4. Check Action Arguments (e.g., CreatePublicOrderRequest or CreatePaymentIntentRequest)
                    if (!restaurantId.HasValue)
                    {
                        foreach (var arg in context.ActionArguments.Values)
                        {
                            if (arg is CreatePublicOrderRequest orderReq && !string.IsNullOrWhiteSpace(orderReq.QrToken))
                            {
                                restaurantId = await ResolveRestaurantIdByQrTokenAsync(dbContext, orderReq.QrToken);
                                break;
                            }
                            else if (arg is CreatePaymentIntentRequest intentReq && intentReq.OrderId != Guid.Empty)
                            {
                                var order = await dbContext.Orders
                                    .IgnoreQueryFilters()
                                    .AsNoTracking()
                                    .FirstOrDefaultAsync(o => o.Id == intentReq.OrderId);

                                if (order != null)
                                {
                                    restaurantId = order.RestaurantId;
                                }
                                break;
                            }
                        }
                    }
                }

                if (restaurantId.HasValue)
                {
                    var hasModule = await entitlementService.HasModuleAsync(restaurantId.Value, _moduleKey);
                    if (!hasModule)
                    {
                        var failure = ApiResponse<object>.Failure($"Restaurant is not entitled to use the '{_moduleKey}' module.");
                        context.Result = new ObjectResult(failure) { StatusCode = 403 };
                        return;
                    }
                }
            }

            await next();
        }

        private static async Task<Guid?> ResolveRestaurantIdByQrTokenAsync(IApplicationDbContext dbContext, string qrToken)
        {
            var rest = await dbContext.Restaurants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.QrToken == qrToken);

            if (rest != null)
            {
                return rest.Id;
            }

            var table = await dbContext.RestaurantTables
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.QrToken == qrToken);

            return table?.RestaurantId;
        }
    }
}
