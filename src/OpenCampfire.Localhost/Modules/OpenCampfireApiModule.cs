using System.Text.RegularExpressions;
using OpenCampfire.Core.Abstractions;
using OpenCampfire.Core.Models;
using OpenCampfire.Core.Output;
using OpenCampfire.Core.Output.Abstractions;
using OpenCampfire.Contracts;

namespace OpenCampfire.Localhost.Modules;

public static class OpenCampfireApiModule
{
    private static readonly Regex LogLine = new(
        @"^(?<timestamp>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}(?:\.\d{3})?) (?<severity>[A-Z]+) (?<message>.*)$",
        RegexOptions.Compiled);

    public static IResult Logs(IAppOutput output, int count = 500)
    {
        if (count is < 1 or > 5000)
            count = 500;

        string logPath = AppOutput.LogFilePath ?? OutputPaths.LogFilePath;

        if (!File.Exists(logPath))
            return TypedResults.Ok(new OpenCampfireLogsResponse(logPath, false, 0, []));

        string[] lines = File.ReadAllLines(logPath);
        var entries = new List<OpenCampfireLogEntry>();

        for (int i = lines.Length - 1; i >= 0 && entries.Count < count; i--)
        {
            string line = lines[i];
            Match match = LogLine.Match(line);
            entries.Add(match.Success
                ? new OpenCampfireLogEntry(match.Groups["timestamp"].Value, match.Groups["severity"].Value, match.Groups["message"].Value)
                : new OpenCampfireLogEntry(string.Empty, string.Empty, line));
        }

        entries.Reverse();

        return TypedResults.Ok(new OpenCampfireLogsResponse(logPath, true, lines.Length, entries));
    }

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

    public static IResult AppStop(IHostApplicationLifetime lifetime)
    {
        lifetime.StopApplication();
        return TypedResults.Ok(new OpenCampfireOperationResponse("OpenCampfire.App is shutting down."));
    }

    public static RouteGroupBuilder MapOpenCampfireApi(this IEndpointRouteBuilder endpoints)
    {
        RouteGroupBuilder api = endpoints.MapGroup("/api");

        api.MapGet("/logs", Logs)
            .WithName("GetOpenCampfireLogs")
            .WithSummary("Get OpenCampfire logs")
            .WithDescription("Returns the latest lines from the OpenCampfire log file.")
            .Produces<OpenCampfireLogsResponse>();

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

        api.MapPost("/app/stop", AppStop)
            .WithName("StopOpenCampfireApp")
            .WithSummary("Stop the OpenCampfire app")
            .WithDescription("Gracefully shuts down the running OpenCampfire.App process.")
            .Produces<OpenCampfireOperationResponse>();

        return api;
    }

    private static OpenCampfireStatusResponse ToResponse(OpenCampfireRuntimeStatus status)
    {
        List<string> commands = [.. status.IsConnected
            ? new[] { "stream start", "stream stop" }
            : new[] { "start" }];
        commands.Add("shutdown");

        return new OpenCampfireStatusResponse(
            status.ConnectionState.ToString().ToLowerInvariant(),
            status.IsConnected,
            status.LastError,
            commands
        );
    }
}