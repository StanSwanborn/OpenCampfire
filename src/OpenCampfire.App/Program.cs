using OpenCampfire.Localhost.Modules;
using OpenCampfire.Core.Extensions;
using OpenCampfire.App.Middleware;
using OpenCampfire.Core.Constants;
using OpenCampfire.App.Services;
using OpenCampfire.App.Locking;
using Microsoft.AspNetCore.Mvc;
using OpenCampfire.Contracts;

// --- Single-instance guard -------------------------------------------------
// OpenCampfire.App is a single long-lived process per user. If another
// instance is already running, bail out immediately.
InstanceLock? instanceLock = InstanceLock.TryAcquire();
if (instanceLock is null)
{
    Console.Error.WriteLine("An OpenCampfire.App instance is already running.");
    return;
}

using (instanceLock)
{
    // --- Web host setup ----------------------------------------------------
    // OpenCampfire.App is a loopback-only ASP.NET Core host that serves both the
    // control API (used by the browser UI and the terminal CLI) and the stream
    // viewer. ContentRootPath is pinned to the executable's directory so that
    // static assets and appsettings resolve correctly when launched via systemd
    // or `opencampfire` regardless of the working directory.
    WebApplicationBuilder builder = WebApplication.CreateBuilder(
        new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory } 
    );

    // Bind the listener to the fixed loopback address instead of a default port
    // guess; the whole surface stays off the public network by design.
    builder.WebHost.UseUrls(OpenCampfireApiDefaults.BaseAddress.ToString());

    // Register the Core engine (Discord + streaming), OpenAPI metadata, and the
    // cross-cutting HTTP concerns (problem details + exception handler).
    builder.Services.AddOpenCampfireOutput();
    builder.Services.AddOpenCampfireCore(builder.Configuration);
    builder.Services.AddOpenApi();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<OpenCampfireExceptionHandler>();

    // Start the background worker (Discord connect / callback loop) as a hosted
    // service so its lifecycle is tied to the web host.
    builder.Services.AddHostedService<OpenCampfireWorker>();

    // Add the browser UI + /ws WebSocket + /stream/watch viewer endpoints.
    builder.Services.AddOpenCampfireWebApp();

    // Add the loopback control API (/api/*) used by the CLI and browser UI.
    builder.Services.AddOpenCampfireControlApi();

    // --- CORS allow-list ---------------------------------------------------
    // Mutating API calls (/api/* non-GET) must come from the stream viewer's own
    // origin. We derive that origin from the configured WatchBaseUrl so there's a
    // single source of truth rather than a second hardcoded URL.
    string watchBaseUrl = builder.Configuration[ConfigConstants.StreamingWatchBaseUrl]
        ?? throw new InvalidOperationException(
            $"Configuration value '{ConfigConstants.StreamingWatchBaseUrl}' is required."
        );

    string allowedOrigin = new Uri(watchBaseUrl).GetLeftPart(UriPartial.Authority);

    WebApplication app = builder.Build();

    // AddOpenCampfireOutput pins the composed writer (console + log file) on
    // the process-wide AppOutput facade; hosts inject IAppOutput when they
    // need it.
    //
    // --- Request pipeline --------------------------------------------------
    // Standard error handling first, then a small origin gate that rejects
    // mutating /api/* requests that don't originate from the allowed viewer
    // origin. GETs are left open so the status/health endpoints stay probeable.
    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.Use(async (context, next) =>
    {
        string origin = context.Request.Headers.Origin.ToString();

        if (context.Request.Path.StartsWithSegments("/api")
            && !HttpMethods.IsGet(context.Request.Method)
            && !string.IsNullOrEmpty(origin)
            && !string.Equals(origin, allowedOrigin, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Forbidden",
                Detail = "Requests from this origin are not allowed.",
                Instance = context.Request.Path
            });
            return;
        }

        await next();
    });

    // Serve the browser UI (static files + default document) and map the
    // WebApp and Control API endpoints.
    app.UseDefaultFiles();
    app.UseStaticFiles();
    app.MapOpenCampfireWebApp();
    app.MapOpenCampfireControlApi();

    // In development only, expose the OpenAPI document for local inspection.
    if (app.Environment.IsDevelopment())
        app.MapOpenApi();

    await app.RunAsync();
}
