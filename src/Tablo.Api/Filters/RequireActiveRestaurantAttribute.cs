using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Tablo.Api.Common;
using Tablo.Application.Common.Interfaces;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;

namespace Tablo.Api.Filters
{
    public class RequireActiveRestaurantAttribute : ActionFilterAttribute
    {
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var currentTenant = context.HttpContext.RequestServices.GetService<ICurrentTenant>();
            if (currentTenant != null && currentTenant.IsTenantSet && currentTenant.Id.HasValue)
            {
                var dbContext = context.HttpContext.RequestServices.GetService<IApplicationDbContext>();
                if (dbContext != null)
                {
                    var restaurant = await dbContext.Restaurants
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(r => r.Id == currentTenant.Id.Value);

                    if (restaurant != null && restaurant.AccessStatus == AccessStatus.Blocked)
                    {
                        var response = ApiResponse<object>.Failure("Your account access has been blocked by the platform administrator.");
                        context.Result = new ObjectResult(response) { StatusCode = 403 };
                        return;
                    }
                }
            }

            await next();
        }
    }
}
