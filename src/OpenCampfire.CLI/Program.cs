using OpenCampfire.Contracts;
using System.Net;
using System.Net.Http.Json;
using OpenCampfire.Output;

using HttpClient client = new()
{
    BaseAddress = OpenCampfireApiDefaults.BaseAddress
};

while (true)
{
    // We are a CLI program that talks to the OpenCampfire.App loopback API.
    // The app may not be running, so we check its status first and report any
    // last error. OpenCampfire is idle by design: a Discord connection is
    // attempted when a stream starts, not on app launch.
    OpenCampfireStatusResponse? status = await GetStatusAsync(client);

    if (status is null)
    {
        OpenCampfireOutput.WriteErrorLine("OpenCampfire.App is unavailable. Start the app, then retry.");
    }
    else if (!string.IsNullOrWhiteSpace(status.LastError))
    {
        OpenCampfireOutput.WriteErrorLine($"Last error: {status.LastError}");
    }

    string commands = status is null
        ? "stream start, exit"
        : string.Join(", ", status.AvailableCommands.Prepend("settings").Append("exit"));
    OpenCampfireOutput.WriteLine(status?.Connected == true
        ? $"Connected to Discord. Commands: {commands}"
        : $"Not connected to Discord. Commands: {commands}");
    Console.Write($"OpenCampfire [{(status?.Connected == true ? "✓" : "✗")}] > ");

    string? input = await Console.In.ReadLineAsync();
    if (input is null)
        return;

    input = input.Trim();
    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        return;

    if (status is not null && input.Equals("stream start", StringComparison.OrdinalIgnoreCase))
    {
        await StartStreamAsync(client);
        continue;
    }

    if (status is not null && input.Equals("stream stop", StringComparison.OrdinalIgnoreCase))
    {
        await SendCommandAsync(client, "/api/stream/stop");
        continue;
    }

    if (status is not null && input.StartsWith("settings", StringComparison.OrdinalIgnoreCase))
    {
        await HandleSettingsCommandAsync(client, input["settings".Length..].Trim());
        continue;
    }

    if (status is not null && input.Equals("shutdown", StringComparison.OrdinalIgnoreCase))
    {
        await SendCommandAsync(client, "/api/app/stop");

        // Give the app a moment to shut down gracefully, then confirm it is gone.
        await Task.Delay(TimeSpan.FromSeconds(1));

        OpenCampfireStatusResponse? afterStop = await GetStatusAsync(client);
        OpenCampfireOutput.WriteLine(afterStop is null
            ? "OpenCampfire.App has stopped."
            : "Stop request sent, but OpenCampfire.App is still responding.");
        continue;
    }

    if (input.Equals("logs", StringComparison.OrdinalIgnoreCase))
    {
        await ShowLogsAsync(client);
        continue;
    }

    OpenCampfireOutput.WriteLine($"Unknown command. Available commands: {commands}.");
}

static async Task StartStreamAsync(HttpClient client)
{
    try
    {
        using HttpResponseMessage response = await client.PostAsync("/api/stream/start", content: null);

        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            // The 409 challenge: Discord integration is enabled but could not
            // be reached. Ask the operator whether to continue without Discord.
            OpenCampfireStreamChallengeResponse? challenge =
                await response.Content.ReadFromJsonAsync<OpenCampfireStreamChallengeResponse>();

            OpenCampfireOutput.WriteErrorLine(challenge?.Detail ?? "Discord could not be reached.");
            Console.Write("Continue streaming without Discord? [y/N] ");
            string? answer = (await Console.In.ReadLineAsync())?.Trim();
            bool continueStreaming = answer is not null
                && (answer.Equals("y", StringComparison.OrdinalIgnoreCase)
                    || answer.Equals("yes", StringComparison.OrdinalIgnoreCase));

            if (challenge is null)
                return;

            await ConfirmChallengeAsync(client, challenge.ChallengeId, continueStreaming);
            return;
        }

        if (!response.IsSuccessStatusCode)
        {
            OpenCampfireApiErrorResponse? error =
                await response.Content.ReadFromJsonAsync<OpenCampfireApiErrorResponse>();

            OpenCampfireOutput.WriteErrorLine(
                error?.Detail ?? $"OpenCampfire.App returned HTTP {(int)response.StatusCode}.");
            return;
        }

        OpenCampfireOperationResponse? result =
            await response.Content.ReadFromJsonAsync<OpenCampfireOperationResponse>();
        if (result is not null)
            OpenCampfireOutput.WriteLine(result.Message);
    }
    catch (HttpRequestException)
    {
        OpenCampfireOutput.WriteErrorLine("OpenCampfire.App is unavailable. Start the app, then retry.");
    }
}

static async Task ConfirmChallengeAsync(HttpClient client, string challengeId, bool continueStreaming)
{
    try
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/stream/start/confirm",
            new OpenCampfireStreamChallengeConfirmRequest(challengeId, continueStreaming));

        if (!response.IsSuccessStatusCode)
        {
            OpenCampfireApiErrorResponse? error =
                await response.Content.ReadFromJsonAsync<OpenCampfireApiErrorResponse>();

            OpenCampfireOutput.WriteErrorLine(
                error?.Detail ?? $"OpenCampfire.App returned HTTP {(int)response.StatusCode}.");
            return;
        }

        OpenCampfireOperationResponse? result =
            await response.Content.ReadFromJsonAsync<OpenCampfireOperationResponse>();
        if (result is not null)
            OpenCampfireOutput.WriteLine(result.Message);
    }
    catch (HttpRequestException)
    {
        OpenCampfireOutput.WriteErrorLine("OpenCampfire.App is unavailable. Start the app, then retry.");
    }
}

static async Task ShowLogsAsync(HttpClient client, int lines = 50)
{
    try
    {
        using HttpResponseMessage response =
            await client.GetAsync($"/api/logs?count={lines}");

        if (!response.IsSuccessStatusCode)
        {
            OpenCampfireApiErrorResponse? error =
                await response.Content.ReadFromJsonAsync<OpenCampfireApiErrorResponse>();
            Console.Error.WriteLine(error?.Detail ?? "Failed to load logs.");
            return;
        }

        OpenCampfireLogsResponse? logs =
            await response.Content.ReadFromJsonAsync<OpenCampfireLogsResponse>();

        if (logs is null)
            return;

        OpenCampfireOutput.WriteLine(logs.Exists
            ? $"Log file: {logs.LogPath} ({logs.TotalLines:N0} lines)"
            : $"Log file: {logs.LogPath} (not created yet)");

        foreach (OpenCampfireLogEntry entry in logs.Entries)
        {
            string timestamp = string.IsNullOrEmpty(entry.Timestamp)
                ? string.Empty
                : $"[{entry.Timestamp}] ";
            string severity = string.IsNullOrEmpty(entry.Severity)
                ? string.Empty
                : $"[{entry.Severity}] ";
            OpenCampfireOutput.WriteLine($"{timestamp}{severity}{entry.Message}");
        }
    }
    catch (HttpRequestException)
    {
        OpenCampfireOutput.WriteErrorLine("OpenCampfire.App is unavailable. Start the app, then retry.");
    }
}

static async Task<OpenCampfireStatusResponse?> GetStatusAsync(HttpClient client)
{
    try
    {
        return await client.GetFromJsonAsync<OpenCampfireStatusResponse>("/api/status");
    }
    catch (HttpRequestException)
    {
        return null;
    }
}

/// <summary>
/// "settings" lists the templated settings and points at the WebApp's dynamic
/// settings page; "settings key=value" edits a single setting through the
/// control API, which validates it against the compile-time template.
/// </summary>
static async Task HandleSettingsCommandAsync(HttpClient client, string argument)
{
    try
    {
        if (argument.Length == 0)
        {
            OpenCampfireSettingDescriptor[]? settings =
                await client.GetFromJsonAsync<OpenCampfireSettingDescriptor[]>("/api/settings");

            if (settings is null || settings.Length == 0)
            {
                OpenCampfireOutput.WriteLine("No settings are templated.");
                return;
            }

            foreach (OpenCampfireSettingDescriptor setting in settings)
            {
                string options = setting.Options is { Count: > 0 }
                    ? $" (options: {string.Join(" | ", setting.Options)})"
                    : string.Empty;
                OpenCampfireOutput.WriteLine(
                    $"{setting.Key} [{setting.Type}] = {setting.Value ?? "(unset)"}{options} — {setting.Label}");
            }

            OpenCampfireOutput.WriteLine(
                "Edit interactively in the settings page: http://opencampfire.localhost:46150/settings.html " +
                "or use 'settings key=value'.");
            return;
        }

        int separator = argument.IndexOf('=');
        if (separator <= 0)
        {
            OpenCampfireOutput.WriteErrorLine(
                "Usage: settings key=value (or 'settings' to list the templated settings).");
            return;
        }

        string key = argument[..separator].Trim();
        string value = argument[(separator + 1)..];

        using HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/api/settings/{Uri.EscapeDataString(key)}",
            new OpenCampfireSettingUpdateRequest(value));

        if (!response.IsSuccessStatusCode)
        {
            OpenCampfireApiErrorResponse? error =
                await response.Content.ReadFromJsonAsync<OpenCampfireApiErrorResponse>();

            OpenCampfireOutput.WriteErrorLine(
                error?.Detail ?? $"OpenCampfire.App returned HTTP {(int)response.StatusCode}.");
            return;
        }

        OpenCampfireOperationResponse? result =
            await response.Content.ReadFromJsonAsync<OpenCampfireOperationResponse>();
        if (result is not null)
            OpenCampfireOutput.WriteLine(result.Message);
    }
    catch (HttpRequestException)
    {
        OpenCampfireOutput.WriteErrorLine("OpenCampfire.App is unavailable. Start the app, then retry.");
    }
}

static async Task SendCommandAsync(HttpClient client, string path)
{
    try
    {
        using HttpResponseMessage response = await client.PostAsync(path, content: null);

        if (!response.IsSuccessStatusCode)
        {
            OpenCampfireApiErrorResponse? error =
                await response.Content.ReadFromJsonAsync<OpenCampfireApiErrorResponse>();

            OpenCampfireOutput.WriteErrorLine(
                error?.Detail ?? $"OpenCampfire.App returned HTTP {(int)response.StatusCode}.");
            return;
        }

        OpenCampfireOperationResponse? result =
            await response.Content.ReadFromJsonAsync<OpenCampfireOperationResponse>();
        if (result is not null)
            OpenCampfireOutput.WriteLine(result.Message);
    }
    catch (HttpRequestException)
    {
        OpenCampfireOutput.WriteErrorLine("OpenCampfire.App is unavailable. Start the app, then retry.");
    }
}
