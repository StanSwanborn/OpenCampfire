using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using OpenCampfire.Contracts;

namespace OpenCampfire.Localhost;

public static class WebApiModule
{
    public static WebApplication UseOpenCampfireLocalhost(this WebApplication app)
    {
        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.MapWebApi();
        app.MapOpenCampfireApi();
        return app;
    }

    public static void MapWebApi(this WebApplication app)
    {
        app.MapGet(
            "/stream/watch",
            () =>
            {
                var indexFile = app.Environment.WebRootFileProvider.GetFileInfo("index.html");

                return indexFile.Exists
                    ? Results.Stream(indexFile.CreateReadStream(), "text/html")
                    : Results.NotFound();
            });

        app.MapGet(
            "/api/stream/resolve",
            Results<Ok<StreamEndpointResponse>, BadRequest<ProblemDetails>> (
                string ticket,
                CancellationToken _) =>
            {
                if (!TryParseTicket(
                        ticket,
                        out string endpoint,
                        out int port))
                {
                    return TypedResults.BadRequest(new ProblemDetails
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Invalid stream ticket",
                        Detail = "The provided ticket is not a valid stream endpoint."
                    });
                }

                return TypedResults.Ok(new StreamEndpointResponse(endpoint, port));
            })
            .WithName("ResolveStreamTicket")
            .WithSummary("Resolve a stream ticket")
            .WithDescription("Returns the IP endpoint encoded by a stream ticket.")
            .Produces<StreamEndpointResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static bool TryParseTicket(string ticket, out string endpoint, out int port)
    {
        endpoint = string.Empty;
        port = 0;

        int separator = ticket.LastIndexOf(':');

        if (separator <= 0 || separator == ticket.Length - 1)
        {
            return false;
        }

        endpoint = ticket[..separator];

        return int.TryParse(ticket[(separator + 1)..], out port);
    }
}