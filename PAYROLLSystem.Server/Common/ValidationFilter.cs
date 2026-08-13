using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PAYROLLSystem.Server.Common;

/// <summary>
/// Runs any registered FluentValidation validator against the action's arguments and
/// turns failures into a standard ValidationProblemDetails, so every endpoint reports
/// bad input the same shape and the client can map errors back to fields.
///
/// Applied globally rather than per-action: a validator that exists but is never
/// invoked is worse than no validator at all.
/// </summary>
public class ValidationFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _services;

    public ValidationFilter(IServiceProvider services)
    {
        _services = services;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var errors = new ModelStateDictionary();

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
            {
                continue;
            }

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());

            if (_services.GetService(validatorType) is not IValidator validator)
            {
                continue;
            }

            var validationContext = new ValidationContext<object>(argument);
            var result = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);

            foreach (var failure in result.Errors)
            {
                errors.AddModelError(Camelize(failure.PropertyName), failure.ErrorMessage);
            }
        }

        if (!errors.IsValid)
        {
            context.Result = new BadRequestObjectResult(new ValidationProblemDetails(errors)
            {
                Title = "One or more fields need attention.",
                Status = StatusCodes.Status400BadRequest
            });

            return;
        }

        await next();
    }

    /// <summary>Match the camelCase JSON the client sent, so errors land on the right field.</summary>
    private static string Camelize(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return propertyName;
        }

        var parts = propertyName.Split('.');

        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length > 0 && char.IsUpper(parts[i][0]))
            {
                parts[i] = char.ToLowerInvariant(parts[i][0]) + parts[i][1..];
            }
        }

        return string.Join('.', parts);
    }
}
