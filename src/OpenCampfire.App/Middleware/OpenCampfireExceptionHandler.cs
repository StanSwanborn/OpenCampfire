using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OpenCampfire.Core.Exceptions;

namespace OpenCampfire.App.Middleware;

internal sealed class OpenCampfireExceptionHandler(
    ILogger<OpenCampfireExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            OpenCampfireConnectionException => (
                StatusCodes.Status503ServiceUnavailable,
                "Discord unavailable",
                "Discord could not connect. Make sure the Discord client is running, then retry."),
            OpenCampfireNotConnectedException => (
                StatusCodes.Status409Conflict,
                "Discord not connected",
                "Connect to Discord before starting a stream."),
            _ => (0, (string?)null, null)
        };

        if (statusCode == 0)
            return false;

        logger.LogWarning(exception, "OpenCampfire API request failed: {Title}", title);

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        }, cancellationToken);

        return true;
    }
}
