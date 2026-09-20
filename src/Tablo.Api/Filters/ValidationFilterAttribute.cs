using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Tablo.Api.Common;

namespace Tablo.Api.Filters
{
    public class ValidationFilterAttribute : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var errors = new Dictionary<string, string[]>();

            foreach (var argument in context.ActionArguments.Values)
            {
                if (argument == null) continue;

                var argumentType = argument.GetType();
                var validatorType = typeof(IValidator<>).MakeGenericType(argumentType);
                var validator = context.HttpContext.RequestServices.GetService(validatorType) as IValidator;

                if (validator != null)
                {
                    var validationContext = new ValidationContext<object>(argument);
                    var validationResult = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);

                    if (!validationResult.IsValid)
                    {
                        foreach (var error in validationResult.Errors)
                        {
                            if (errors.ContainsKey(error.PropertyName))
                            {
                                var existing = errors[error.PropertyName].ToList();
                                existing.Add(error.ErrorMessage);
                                errors[error.PropertyName] = existing.ToArray();
                            }
                            else
                            {
                                errors[error.PropertyName] = new[] { error.ErrorMessage };
                            }
                        }
                    }
                }
            }

            if (errors.Count > 0)
            {
                var logger = context.HttpContext.RequestServices.GetService(typeof(Microsoft.Extensions.Logging.ILogger<ValidationFilterAttribute>)) as Microsoft.Extensions.Logging.ILogger<ValidationFilterAttribute>;
                logger?.LogWarning("Validation failed for {Path} with errors: {@Errors}", context.HttpContext.Request.Path, errors.Keys);

                var response = ApiResponse<object>.Failure(errors, "Validation failed.");
                context.Result = new BadRequestObjectResult(response);
                return;
            }

            await next();
        }
    }
}
