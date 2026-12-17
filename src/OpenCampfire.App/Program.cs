using System.Net;
using Microsoft.AspNetCore.Mvc;
using OpenCampfire.App.Middleware;
using OpenCampfire.App.Services;
using OpenCampfire.Contracts;
using OpenCampfire.Core.Extensions;
using OpenCampfire.Localhost.Modules;

string lockDirectory = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "OpenCampfire");
Directory.CreateDirectory(lockDirectory);

FileStream instanceLock;
try
{
    instanceLock = new FileStream(
        Path.Combine(lockDirectory, "app.lock"),
        FileMode.OpenOrCreate,
        FileAccess.ReadWrite,
        FileShare.None);
}
catch (IOException)
{
    Console.Error.WriteLine("An OpenCampfire.App instance is already running.");
    return;
}

using (instanceLock)
{
    WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
    {
        Args = args,
        ContentRootPath = AppContext.BaseDirectory
    });

    builder.WebHost.UseUrls(OpenCampfireApiDefaults.BaseAddress.ToString());
    builder.Services.AddOpenCampfireCore(builder.Configuration);
    builder.Services.AddOpenApi();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<OpenCampfireExceptionHandler>();
    builder.Services.AddHostedService<OpenCampfireWorker>();
    builder.Services.AddWatchStreamWebApi();

    string watchBaseUrl = builder.Configuration["OpenCampfire:Streaming:WatchBaseUrl"]
        ?? throw new InvalidOperationException(
            "Configuration value 'OpenCampfire:Streaming:WatchBaseUrl' is required.");
    string allowedOrigin = new Uri(watchBaseUrl).GetLeftPart(UriPartial.Authority);

    WebApplication app = builder.Build();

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

    app.UseOpenCampfireLocalhost();

    if (app.Environment.IsDevelopment())
        app.MapOpenApi();

    await app.RunAsync();
}
