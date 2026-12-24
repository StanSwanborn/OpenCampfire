using OpenCampfire.Output.Abstractions;
using OpenCampfire.Core.Abstractions;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using OpenCampfire.Core.Models;
using OpenCampfire.Contracts;
using OpenCampfire.Output;

namespace OpenCampfire.Localhost.Modules;

/// <summary>
/// The loopback control API: the /api endpoints that the terminal CLI and the
/// browser UI use to operate the app.
/// </summary>
public static class OpenCampfireControlApiModule
{
    private static readonly Regex LogLine = new(
        @"^(?<timestamp>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}(?:\.\d{3})?) (?<severity>[A-Z]+) (?<message>.*)$",
        RegexOptions.Compiled);

    /// <summary>
    /// Registers the control API's DI services. Kept as a seam for future
    /// control-API services.
    /// </summary>
    public static IServiceCollection AddOpenCampfireControlApi(this IServiceCollection services)
    {
        return services;
    }

    public static IResult Logs(int count = 500)
    {
        if (count is < 1 or > 5000)
            count = 500;

        IReadOnlyList<string> logPaths = OpenCampfireOutput.LogFilePaths;
        var responses = new List<OpenCampfireLogsResponse>(logPaths.Count);

        foreach (string logPath in logPaths)
        {
            if (!File.Exists(logPath))
            {
                responses.Add(new OpenCampfireLogsResponse(logPath, false, 0, []));
                continue;
            }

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
            responses.Add(new OpenCampfireLogsResponse(logPath, true, lines.Length, entries));
        }

        return TypedResults.Ok(responses);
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

    public static RouteGroupBuilder MapOpenCampfireControlApi(this IEndpointRouteBuilder endpoints)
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

        api.MapGet("/stream/resolve", ResolveStream)
            .WithName("ResolveStreamTicket")
            .WithSummary("Resolve a stream ticket")
            .WithDescription("Returns the IP endpoint encoded by a stream ticket.")
            .Produces<StreamEndpointResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return api;
    }

    private static IResult ResolveStream(
        string ticket,
        CancellationToken _)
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