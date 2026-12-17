using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using OpenCampfire.Contracts;
using OpenCampfire.Core.Abstractions.Interfaces;
using OpenCampfire.Core;

namespace OpenCampfire.Localhost;

public static class OpenCampfireApiModule
{
    public static RouteGroupBuilder MapOpenCampfireApi(this IEndpointRouteBuilder endpoints)
    {
        RouteGroupBuilder api = endpoints.MapGroup("/api");

        api.MapGet(
                "/status",
                (IOpenCampfire openCampfire, CancellationToken _) =>
                    TypedResults.Ok(ToResponse(openCampfire.Status)))
            .WithName("GetOpenCampfireStatus")
            .WithSummary("Get OpenCampfire status")
            .WithDescription("Returns the Discord connection state and available commands.")
            .Produces<OpenCampfireStatusResponse>();

        api.MapPost(
                "/discord/start",
                async Task<Ok<OpenCampfireStatusResponse>> (
                    IOpenCampfire openCampfire,
                    CancellationToken cancellationToken) =>
                {
                    await openCampfire.ConnectAsync(cancellationToken);
                    return TypedResults.Ok(ToResponse(openCampfire.Status));
                })
            .WithName("StartDiscordConnection")
            .WithSummary("Connect OpenCampfire to Discord")
            .WithDescription("Attempts Discord authorization and connection, or retries after a failure.")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        api.MapPost(
                "/stream/start",
                async Task<Ok<OpenCampfireOperationResponse>> (
                    IOpenCampfire openCampfire,
                    CancellationToken cancellationToken) =>
                {
                    await openCampfire.StartStreamingAsync(cancellationToken);
                    return TypedResults.Ok(new OpenCampfireOperationResponse("Streaming started."));
                })
            .WithName("StartOpenCampfireStream")
            .WithSummary("Start streaming")
            .WithDescription("Starts screen streaming through the OpenCampfire core.")
            .ProducesProblem(StatusCodes.Status409Conflict);

        api.MapPost(
                "/stream/stop",
                async Task<Ok<OpenCampfireOperationResponse>> (
                    IOpenCampfire openCampfire,
                    CancellationToken cancellationToken) =>
                {
                    await openCampfire.StopStreamingAsync(cancellationToken);
                    return TypedResults.Ok(new OpenCampfireOperationResponse("Streaming stopped."));
                })
            .WithName("StopOpenCampfireStream")
            .WithSummary("Stop streaming")
            .WithDescription("Stops an active OpenCampfire stream.");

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
            commands);
    }
}
