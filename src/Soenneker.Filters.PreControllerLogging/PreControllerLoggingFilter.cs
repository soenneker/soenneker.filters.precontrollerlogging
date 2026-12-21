using Soenneker.Filters.PreControllerLogging.Abstract;
using System;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Soenneker.Constants.Apis;

namespace Soenneker.Filters.PreControllerLogging;

/// <summary>
/// An MVC action filter that records that a controller was reached and logs the request headers and body when model validation fails.
/// </summary>
/// <inheritdoc cref="IPreControllerLoggingFilter" />
public sealed class PreControllerLoggingFilterAttribute : ActionFilterAttribute, IPreControllerLoggingFilter
{
    private static readonly object _controllerHit = true;
    private static readonly Action<ILogger, string, PathString, List<string>, Exception?> _logInvalid =
        LoggerMessage.Define<string, PathString, List<string>>(LogLevel.Warning, default,
            "Model validation failed for {Method} {Path}. Invalid fields: {InvalidFields}",
            new LogDefineOptions { SkipEnabledCheck = true });

    /// <summary>
    /// Executes the on action execution async operation.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="next">The next.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public override Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        context.HttpContext.Items[ApiConstants.ControllerHitFlag] = _controllerHit;

        if (!context.ModelState.IsValid)
        {
            var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<PreControllerLoggingFilterAttribute>>();

            if (logger.IsEnabled(LogLevel.Warning))
            {
                var invalidFields = new List<string>(Math.Min(context.ModelState.ErrorCount, context.ModelState.Count));
                foreach (KeyValuePair<string, Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateEntry> entry in context.ModelState)
                {
                    if (entry.Value is { Errors.Count: > 0 })
                        invalidFields.Add(entry.Key);
                }

                _logInvalid(logger, context.HttpContext.Request.Method,
                    context.HttpContext.Request.Path, invalidFields, null);
            }
        }

        return base.OnActionExecutionAsync(context, next);
    }
}
