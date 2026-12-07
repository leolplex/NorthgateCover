using Microsoft.AspNetCore.Diagnostics;

namespace Northgate.Api.Errors;

/// <summary>Turns binding failures and unexpected exceptions into the single error format.</summary>
public static class ExceptionHandling
{
    public static IServiceCollection AddNorthgateErrorHandling(this IServiceCollection services)
    {
        // Binding failures throw BadHttpRequestException in every environment, so the
        // handler below can answer REQUEST_MALFORMED instead of an empty 400.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        return services;
    }

    public static IApplicationBuilder UseNorthgateErrorHandling(this IApplicationBuilder app)
    {
        // An unknown path or method ends with an empty 404 or 405; give it the error format too.
        app.UseStatusCodePages(async statusContext =>
        {
            var http = statusContext.HttpContext;
            if (ProblemResults.ForEmptyStatus(http.Response.StatusCode) is { } result)
            {
                await result.ExecuteAsync(http);
            }
        });

        return app.UseExceptionHandler(handler => handler.Run(async context =>
        {
            var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            if (exception is not BadHttpRequestException)
            {
                var logger = context.RequestServices.GetRequiredService<ILoggerFactory>()
                    .CreateLogger(typeof(ExceptionHandling));
                LogUnhandled(logger, exception);
            }

            var result = exception is BadHttpRequestException
                ? ProblemResults.Malformed()
                : ProblemResults.Internal();
            await result.ExecuteAsync(context);
        }));
    }

    private static readonly Action<ILogger, Exception?> _logUnhandled = LoggerMessage.Define(
        LogLevel.Error, new EventId(1, "UnhandledException"), "Unhandled exception while processing the request.");

    private static void LogUnhandled(ILogger logger, Exception? exception) => _logUnhandled(logger, exception);
}
