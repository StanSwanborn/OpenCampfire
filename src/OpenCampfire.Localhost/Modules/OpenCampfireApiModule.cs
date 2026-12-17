using OpenCampfire.Core.Abstractions.Interfaces;
using OpenCampfire.Contracts;
using OpenCampfire.Core;

namespace OpenCampfire.Localhost.Modules;

public static class OpenCampfireApiModule
{
    public static async Task<IResult> Status(IOpenCampfire openCampfire) => TypedResults.Ok(ToResponse(openCampfire.Status));

    public static async Task<IResult> DiscordConnect(IOpenCampfire openCampfire, CancellationToken cancellationToken)
    {
        await openCampfire.ConnectAsync(cancellationToken);
        return TypedResults.Ok(ToResponse(openCampfire.Status));
    }

    public static async Task<IResult> StreamingStart(IOpenCampfire openCampfire, CancellationToken cancellationToken)
    {
        await openCampfire.StartStreamingAsync(cancellationToken);
        return TypedResults.Ok(new OpenCampfireOperationResponse("Streaming started."));
    }

    public static async Task<IResult> StreamingStop(IOpenCampfire openCampfire, CancellationToken cancellationToken)
    {
        await openCampfire.StopStreamingAsync(cancellationToken);
        return TypedResults.Ok(new OpenCampfireOperationResponse("Streaming stopped."));
    }

    public static RouteGroupBuilder MapOpenCampfireApi(this IEndpointRouteBuilder endpoints)
    {
        RouteGroupBuilder api = endpoints.MapGroup("/api");

        api.MapGet("/status", Status)
            .WithName("GetOpenCampfireStatus")
            .WithSummary("Get OpenCampfire status")
            .WithDescription("Returns the Discord connection state and available commands.")
            .Produces<OpenCampfireStatusResponse>();

        api.MapPost("/discord/connect", DiscordConnect)
            .WithName("StartDiscordConnection")
            .WithSummary("Connect OpenCampfire to Discord")
            .WithDescription("Attempts Discord authorization and connection, or retries after a failure.")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        api.MapPost("/stream/start", StreamingStart)
            .WithName("StartOpenCampfireStream")
            .WithSummary("Start streaming")
            .WithDescription("Starts screen streaming through the OpenCampfire core.")
            .Produces<OpenCampfireOperationResponse>();

        api.MapPost("/stream/stop", StreamingStop)
            .WithName("StopOpenCampfireStream")
            .WithSummary("Stop streaming")
            .WithDescription("Stops an active OpenCampfire stream.")
            .Produces<OpenCampfireOperationResponse>();

        return api;
    }

    private static OpenCampfireStatusResponse ToResponse(OpenCampfireRuntimeStatus status)
    {
        IReadOnlyList<string> commands = status.IsConnected
            ? ["stream start", "stream stop"]
            : ["start"];

        return new OpenCampfireStatusResponse(
            status.ConnectionState.ToString().ToLowerInvariant(),
            status.IsConnected,
            status.LastError,
            commands
        );
    }
}