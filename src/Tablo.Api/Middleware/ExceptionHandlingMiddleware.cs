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
                _logger.LogError(ex, "An unhandled exception occurred: {Message}", ex.Message);
                await HandleExceptionAsync(context, ex);
            }
        }

        private Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var code = HttpStatusCode.InternalServerError;
            string result;

            context.Response.ContentType = "application/json";

            switch (exception)
            {
                case ValidationException validationException:
                    code = HttpStatusCode.BadRequest;
                    var valResponse = ApiResponse<object>.Failure(validationException.Errors, "Validation failed.");
                    result = JsonSerializer.Serialize(valResponse);
                    break;

                case DomainException domainException:
                    code = HttpStatusCode.BadRequest;
                    var domResponse = ApiResponse<object>.Failure(domainException.Message);
                    result = JsonSerializer.Serialize(domResponse);
                    break;

                case ConflictException conflictException:
                    code = HttpStatusCode.Conflict;
                    var conflictResponse = ApiResponse<object>.Failure(conflictException.Message);
                    result = JsonSerializer.Serialize(conflictResponse);
                    break;

                case KeyNotFoundException:
                    code = HttpStatusCode.NotFound;
                    var notFoundResponse = ApiResponse<object>.Failure("The requested resource was not found.");
                    result = JsonSerializer.Serialize(notFoundResponse);
                    break;

                case UnauthorizedAccessException unauthorizedAccessException:
                    code = HttpStatusCode.Forbidden;
                    var unauthorizedResponse = ApiResponse<object>.Failure(unauthorizedAccessException.Message);
                    result = JsonSerializer.Serialize(unauthorizedResponse);
                    break;

                default:
                    code = HttpStatusCode.InternalServerError;
                    var message = _env.IsDevelopment()
                        ? exception.ToString()
                        : "An unexpected error occurred on the server.";
                    var errResponse = ApiResponse<object>.Failure(message);
                    result = JsonSerializer.Serialize(errResponse);
                    break;
            }

            context.Response.StatusCode = (int)code;

            return context.Response.WriteAsync(result);
        }
    }
}
