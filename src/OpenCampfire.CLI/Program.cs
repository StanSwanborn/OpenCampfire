using OpenCampfire.Contracts;
using System.Net.Http.Json;
using OpenCampfire.Output;

using HttpClient client = new()
{
    BaseAddress = OpenCampfireApiDefaults.BaseAddress
};

while (true)
{
    // We are a CLI program that talks to the OpenCampfire.App loopback API. 
    // The app may not be running, so we check its status first and report any last error. 
    // Then we prompt for a command and send it to the app.
    OpenCampfireStatusResponse? status = await GetStatusAsync(client);
    bool connected = status?.Connected == true;

    if (status is null)
    {
        OpenCampfireOutput.WriteErrorLine("OpenCampfire.App is unavailable. Start the app, then retry.");
    }
    else if (!string.IsNullOrWhiteSpace(status.LastError))
    {
        OpenCampfireOutput.WriteErrorLine($"Last error: {status.LastError}");
    }

    string commands = status is null
        ? "start, exit"
        : string.Join(", ", status.AvailableCommands.Append("exit"));
    OpenCampfireOutput.WriteLine(connected
        ? $"Connected. Commands: {commands}"
        : $"Disconnected. Commands: {commands}");
    Console.Write($"OpenCampfire [{(connected ? "✓" : "✗")}] > ");

    string? input = await Console.In.ReadLineAsync();
    if (input is null)
        return;

    input = input.Trim();
    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        return;

    if (!connected && input.Equals("start", StringComparison.OrdinalIgnoreCase))
    {
        await SendCommandAsync(client, "/api/discord/start");
        continue;
    }

    if (input.Equals("logs", StringComparison.OrdinalIgnoreCase))
    {
        await ShowLogsAsync(client);
        continue;
    }

    if (connected && input.Equals("stream start", StringComparison.OrdinalIgnoreCase))
    {
        await SendCommandAsync(client, "/api/stream/start");
        continue;
    }

    if (connected && input.Equals("stream stop", StringComparison.OrdinalIgnoreCase))
    {
        await SendCommandAsync(client, "/api/stream/stop");
        continue;
    }

    if (connected && input.Equals("shutdown", StringComparison.OrdinalIgnoreCase))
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

    OpenCampfireOutput.WriteLine($"Unknown command. Available commands: {commands}.");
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

        if (path == "/api/discord/start")
        {
            OpenCampfireStatusResponse? status =
                await response.Content.ReadFromJsonAsync<OpenCampfireStatusResponse>();

            OpenCampfireOutput.WriteLine(status?.Connected == true
                ? "Connected to Discord."
                : "Discord connection attempt finished.");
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
