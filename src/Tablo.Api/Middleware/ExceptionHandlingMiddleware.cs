using System;
using System.Collections.Generic;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Tablo.Api.Common;
using Tablo.Application.Common.Exceptions;
using Tablo.Domain.Exceptions;

namespace Tablo.Api.Middleware
{
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;
        private readonly IHostEnvironment _env;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger, IHostEnvironment env)
        {
            _next = next;
            _logger = logger;
            _env = env;
        }

        public async Task InvokeAsync(HttpContext context, Tablo.Application.Common.Interfaces.ICurrentUser currentUser, Tablo.Application.Common.Interfaces.ICurrentTenant currentTenant)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex, currentUser, currentTenant);
            }
        }

        private Tablo.Application.PlatformAdmin.ExceptionDetail BuildExceptionDetail(Exception ex)
        {
            return new Tablo.Application.PlatformAdmin.ExceptionDetail
            {
                ExceptionType = ex.GetType().Name,
                Message = ex.Message,
                StackTrace = ex.StackTrace ?? string.Empty,
                InnerException = ex.InnerException != null ? BuildExceptionDetail(ex.InnerException) : null
            };
        }

        private Task HandleExceptionAsync(HttpContext context, Exception exception, Tablo.Application.Common.Interfaces.ICurrentUser currentUser, Tablo.Application.Common.Interfaces.ICurrentTenant currentTenant)
        {
            var code = HttpStatusCode.InternalServerError;
            string result;

            context.Response.ContentType = "application/json";
            
            var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

            var userId = currentUser.IsAuthenticated && currentUser.Id.HasValue ? currentUser.Id.Value.ToString() : "anonymous";
            var role = currentUser.IsAuthenticated && !string.IsNullOrEmpty(currentUser.Role) ? currentUser.Role : "anonymous";
            var restaurantId = currentTenant.IsTenantSet && currentTenant.Id.HasValue ? currentTenant.Id.Value.ToString() : "null";

            string? correlationIdStr = null;
            if (context.Request.Headers.TryGetValue("X-Correlation-ID", out var correlationId))
            {
                correlationIdStr = correlationId.ToString();
            }
            else if (context.Response.Headers.TryGetValue("X-Correlation-ID", out var responseCorrelationId))
            {
                correlationIdStr = responseCorrelationId.ToString();
            }

            var httpMethod = context.Request.Method;
            var requestPath = context.Request.Path;
            var exceptionType = exception.GetType().Name;

            using (Serilog.Context.LogContext.PushProperty("UserId", userId))
            using (Serilog.Context.LogContext.PushProperty("Role", role))
            using (Serilog.Context.LogContext.PushProperty("RestaurantId", restaurantId))
            using (Serilog.Context.LogContext.PushProperty("HttpMethod", httpMethod))
            using (Serilog.Context.LogContext.PushProperty("RequestPath", requestPath))
            using (Serilog.Context.LogContext.PushProperty("ExceptionType", exceptionType))
            {
                switch (exception)
                {
                    case ValidationException validationException:
                        code = HttpStatusCode.BadRequest;
                        using (Serilog.Context.LogContext.PushProperty("StatusCode", (int)code))
                        {
                            _logger.LogWarning("Validation exception occurred for request {HttpMethod} {RequestPath}: {Message}", httpMethod, requestPath, validationException.Message);
                        }
                        var valResponse = ApiResponse<object>.Failure(validationException.Errors, "Validation failed.");
                        result = JsonSerializer.Serialize(valResponse, jsonOptions);
                        break;

                    case DomainException domainException:
                        code = HttpStatusCode.BadRequest;
                        using (Serilog.Context.LogContext.PushProperty("StatusCode", (int)code))
                        {
                            _logger.LogWarning("Domain exception occurred for request {HttpMethod} {RequestPath}: {Message}", httpMethod, requestPath, domainException.Message);
                        }
                        var domResponse = ApiResponse<object>.Failure(domainException.Message);
                        result = JsonSerializer.Serialize(domResponse, jsonOptions);
                        break;

                    case ConflictException conflictException:
                        code = HttpStatusCode.Conflict;
                        using (Serilog.Context.LogContext.PushProperty("StatusCode", (int)code))
                        {
                            _logger.LogWarning("Conflict exception occurred for request {HttpMethod} {RequestPath}: {Message}", httpMethod, requestPath, conflictException.Message);
                        }
                        var conflictResponse = ApiResponse<object>.Failure(conflictException.Message);
                        result = JsonSerializer.Serialize(conflictResponse, jsonOptions);
                        break;

                    case KeyNotFoundException:
                        code = HttpStatusCode.NotFound;
                        using (Serilog.Context.LogContext.PushProperty("StatusCode", (int)code))
                        {
                            _logger.LogWarning("KeyNotFound exception occurred for request {HttpMethod} {RequestPath}", httpMethod, requestPath);
                        }
                        var notFoundResponse = ApiResponse<object>.Failure("The requested resource was not found.");
                        result = JsonSerializer.Serialize(notFoundResponse, jsonOptions);
                        break;

                    case UnauthorizedAccessException unauthorizedAccessException:
                        code = HttpStatusCode.Forbidden;
                        using (Serilog.Context.LogContext.PushProperty("StatusCode", (int)code))
                        {
                            _logger.LogWarning("Unauthorized access attempt for request {HttpMethod} {RequestPath}: {Message}", httpMethod, requestPath, unauthorizedAccessException.Message);
                        }
                        var unauthorizedResponse = ApiResponse<object>.Failure(unauthorizedAccessException.Message);
                        result = JsonSerializer.Serialize(unauthorizedResponse, jsonOptions);
                        break;

                    default:
                        code = HttpStatusCode.InternalServerError;
                        var exceptionDetail = BuildExceptionDetail(exception);
                        
                        using (Serilog.Context.LogContext.PushProperty("StatusCode", (int)code))
                        using (Serilog.Context.LogContext.PushProperty("ExceptionDetail", exceptionDetail, destructureObjects: true))
                        using (Serilog.Context.LogContext.PushProperty("Environment", _env.EnvironmentName))
                        using (Serilog.Context.LogContext.PushProperty("TraceId", context.TraceIdentifier))
                        {
                            _logger.LogError(exception, "An unhandled exception occurred processing request {HttpMethod} {RequestPath}: {Message}", httpMethod, requestPath, exception.Message);
                        }
                        var message = _env.IsDevelopment()
                            ? exception.ToString()
                            : "An unexpected error occurred on the server.";
                        var errResponse = ApiResponse<object>.Failure(message);
                        
                        if (correlationIdStr != null)
                        {
                            errResponse.CorrelationId = correlationIdStr;
                        }

                        result = JsonSerializer.Serialize(errResponse, jsonOptions);
                        break;
                }
            }

            context.Response.StatusCode = (int)code;

            return context.Response.WriteAsync(result);
        }
    }
}
