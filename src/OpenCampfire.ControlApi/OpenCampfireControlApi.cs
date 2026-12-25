using Microsoft.Extensions.DependencyInjection;
using OpenCampfire.Core.Abstractions;
using OpenCampfire.Core.Settings;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OpenCampfire.Core.Exceptions;
using OpenCampfire.Core.Models;
using OpenCampfire.Contracts;
using OpenCampfire.Output;

namespace OpenCampfire.ControlApi;

/// <summary>
/// The loopback control API: the /api endpoints that the terminal CLI and the
/// browser UI use to operate the app.
/// </summary>
public static class OpenCampfireControlApi
{
    private static readonly Regex LogLine = new(
        @"^(?<timestamp>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}(?:\.\d{3})?) (?<severity>[A-Z]+) (?<message>.*)$",
        RegexOptions.Compiled
    );

    /// <summary>
    /// Registers the control API's DI services. 
    /// Kept as a seam for future control-API services.
    /// </summary>
    public static IServiceCollection AddOpenCampfireControlApi(this IServiceCollection services) => services;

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

    public static async Task<IResult> Status(IOpenCampfire openCampfire) =>
        TypedResults.Ok(ToResponse(openCampfire.Status, openCampfire.IsDiscordIntegrationEnabled));

    public static async Task<IResult> DiscordConnect(IOpenCampfire openCampfire, CancellationToken cancellationToken)
    {
        await openCampfire.ConnectAsync(cancellationToken);
        return TypedResults.Ok(ToResponse(openCampfire.Status, openCampfire.IsDiscordIntegrationEnabled));
    }

    public static async Task<IResult> StreamingStart(IOpenCampfire openCampfire, CancellationToken cancellationToken)
    {
        try
        {
            await openCampfire.StartStreamingAsync(cancellationToken);
        }
        catch (OpenCampfireStreamChallengeException challenge)
        {
            // Discord is enabled for this install but unreachable: hand the
            // client the continue-anyways/cancel choice.
            return TypedResults.Conflict(new OpenCampfireStreamChallengeResponse(
                challenge.ChallengeId,
                challenge.Message));
        }
        catch (OpenCampfireNotConnectedException)
        {
            // Integration is disabled for this install; streaming proceeds
            // without Discord and no challenge is raised.
        }

        return TypedResults.Ok(new OpenCampfireOperationResponse("Streaming started."));
    }

    public static IResult StreamingStartConfirm(
        OpenCampfireStreamChallengeConfirmRequest request,
        IOpenCampfire openCampfire)
    {
        if (!openCampfire.ResolveStreamChallenge(request.ChallengeId, request.Continue))
        {
            return TypedResults.NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Unknown challenge",
                Detail = "The stream challenge is no longer pending."
            });
        }

        return TypedResults.Ok(new OpenCampfireOperationResponse(request.Continue
            ? "Streaming will continue without Discord."
            : "Stream start cancelled."));
    }

    public static async Task<IResult> StreamingStop(IOpenCampfire openCampfire, CancellationToken cancellationToken)
    {
        await openCampfire.StopStreamingAsync(cancellationToken);
        return TypedResults.Ok(new OpenCampfireOperationResponse("Streaming stopped."));
    }

    /// <summary>
    /// Lists every templated setting paired with its current value. The
    /// dynamic settings page is rendered entirely from these descriptors.
    /// </summary>
    public static IResult GetSettings(ConfigSettingService settings) =>
        TypedResults.Ok(settings.GetDescriptors().Select(ToDescriptor).ToArray());

    /// <summary>
    /// Validates and persists an edit to a templated setting. Returns 404 when
    /// the key is not templated and 400 when the value fails validation.
    /// </summary>
    public static IResult UpdateSetting(
        string key,
        OpenCampfireSettingUpdateRequest request,
        ConfigSettingService settings)
    {
        if (settings.TryUpdate(key, request.Value))
            return TypedResults.Ok(new OpenCampfireOperationResponse($"Setting '{key}' updated."));

        return TypedResults.BadRequest(new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid setting",
            Detail = $"'{key}' is not a known setting, or the value does not satisfy its template."
        });
    }

    private static OpenCampfireSettingDescriptor ToDescriptor(ConfigSettingDescriptor descriptor) =>
        new(
            descriptor.Key,
            descriptor.Type.ToString().ToLowerInvariant(),
            descriptor.Label,
            descriptor.Description,
            descriptor.Options,
            descriptor.Value);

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
            .WithDescription("Attempts Discord authorization and connection. Only allowed while the persistent [DISCORD] integration setting is enabled.")
            .Produces<OpenCampfireStatusResponse>()
            .ProducesProblem(StatusCodes.Status409Conflict);

        api.MapPost("/stream/start", StreamingStart)
            .WithName("StartOpenCampfireStream")
            .WithSummary("Start streaming")
            .WithDescription("Starts screen streaming. When Discord integration is enabled but unreachable, returns a 409 challenge that must be confirmed via /api/stream/start/confirm.")
            .Produces<OpenCampfireOperationResponse>()
            .Produces<OpenCampfireStreamChallengeResponse>(StatusCodes.Status409Conflict);

        api.MapPost("/stream/start/confirm", StreamingStartConfirm)
            .WithName("ConfirmOpenCampfireStreamStart")
            .WithSummary("Answer a stream-start challenge")
            .WithDescription("Confirms that streaming continues without Discord, or cancels the start.")
            .Produces<OpenCampfireOperationResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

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

        api.MapGet("/settings", GetSettings)
            .WithName("GetOpenCampfireSettings")
            .WithSummary("List the templated settings and their current values")
            .WithDescription("Returns one descriptor per compile-time settings template; the settings page is rendered from these.")
            .Produces<IReadOnlyList<OpenCampfireSettingDescriptor>>();

        api.MapPut("/settings/{key}", UpdateSetting)
            .WithName("UpdateOpenCampfireSetting")
            .WithSummary("Update a templated setting")
            .WithDescription("Validates the value against the setting's compile-time template and persists it to OpenCampfire.config.")
            .Produces<OpenCampfireOperationResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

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

    private static OpenCampfireStatusResponse ToResponse(
        OpenCampfireRuntimeStatus status,
        bool discordIntegrationEnabled)
    {
        List<string> commands = [.. status.IsConnected
            ? new[] { "stream start", "stream stop" }
            : new[] { "stream start" }];
        commands.Add("shutdown");

        return new OpenCampfireStatusResponse(
            status.ConnectionState.ToString().ToLowerInvariant(),
            status.IsConnected,
            discordIntegrationEnabled,
            status.LastError,
            commands
        );
    }
}