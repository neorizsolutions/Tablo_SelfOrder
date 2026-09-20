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

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex);
            }
        }

        private Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var code = HttpStatusCode.InternalServerError;
            string result;

            context.Response.ContentType = "application/json";
            
            var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

            switch (exception)
            {
                case ValidationException validationException:
                    code = HttpStatusCode.BadRequest;
                    var valResponse = ApiResponse<object>.Failure(validationException.Errors, "Validation failed.");
                    result = JsonSerializer.Serialize(valResponse, jsonOptions);
                    break;

                case DomainException domainException:
                    _logger.LogWarning("Domain exception occurred: {Message}", domainException.Message);
                    code = HttpStatusCode.BadRequest;
                    var domResponse = ApiResponse<object>.Failure(domainException.Message);
                    result = JsonSerializer.Serialize(domResponse, jsonOptions);
                    break;

                case ConflictException conflictException:
                    _logger.LogWarning("Conflict exception occurred: {Message}", conflictException.Message);
                    code = HttpStatusCode.Conflict;
                    var conflictResponse = ApiResponse<object>.Failure(conflictException.Message);
                    result = JsonSerializer.Serialize(conflictResponse, jsonOptions);
                    break;

                case KeyNotFoundException:
                    _logger.LogWarning("KeyNotFound exception occurred for request {Path}", context.Request.Path);
                    code = HttpStatusCode.NotFound;
                    var notFoundResponse = ApiResponse<object>.Failure("The requested resource was not found.");
                    result = JsonSerializer.Serialize(notFoundResponse, jsonOptions);
                    break;

                case UnauthorizedAccessException unauthorizedAccessException:
                    _logger.LogWarning("Unauthorized access attempt for request {Path}: {Message}", context.Request.Path, unauthorizedAccessException.Message);
                    code = HttpStatusCode.Forbidden;
                    var unauthorizedResponse = ApiResponse<object>.Failure(unauthorizedAccessException.Message);
                    result = JsonSerializer.Serialize(unauthorizedResponse, jsonOptions);
                    break;

                default:
                    _logger.LogError(exception, "An unhandled exception occurred: {Message}", exception.Message);
                    code = HttpStatusCode.InternalServerError;
                    var message = _env.IsDevelopment()
                        ? exception.ToString()
                        : "An unexpected error occurred on the server.";
                    var errResponse = ApiResponse<object>.Failure(message);
                    
                    if (context.Request.Headers.TryGetValue("X-Correlation-ID", out var correlationId))
                    {
                        errResponse.CorrelationId = correlationId.ToString();
                    }
                    else if (context.Response.Headers.TryGetValue("X-Correlation-ID", out var responseCorrelationId))
                    {
                        errResponse.CorrelationId = responseCorrelationId.ToString();
                    }

                    result = JsonSerializer.Serialize(errResponse, jsonOptions);
                    break;
            }

            context.Response.StatusCode = (int)code;

            return context.Response.WriteAsync(result);
        }
    }
}
