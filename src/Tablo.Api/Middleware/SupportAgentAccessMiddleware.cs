using Tablo.Api.Common;
using Microsoft.AspNetCore.Mvc.Controllers;
using Tablo.Api.Controllers.v1;

namespace Tablo.Api.Middleware;

// A support login must never inherit generic authenticated restaurant endpoints.
public class SupportAgentAccessMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.User.IsInRole("SupportAgent"))
        {
            var action = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
            var controller = action?.ControllerTypeInfo.AsType();
            var allowed = controller == typeof(SupportController)
                || (controller == typeof(AuthController) && action!.ActionName is "Me" or "Refresh" or "Revoke" or "Login");
            if (!allowed)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(ApiResponse<object>.Failure("This account has access to Support only."));
                return;
            }
        }
        await next(context);
    }
}
