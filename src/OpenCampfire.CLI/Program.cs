using System.Net.Http.Json;
using OpenCampfire.Contracts;

using HttpClient client = new()
{
    BaseAddress = OpenCampfireApiDefaults.BaseAddress
};

while (true)
{
    OpenCampfireStatusResponse? status = await GetStatusAsync(client);
    bool connected = status?.Connected == true;

    if (status is null)
    {
        Console.WriteLine("OpenCampfire.App is unavailable. Start the app, then retry.");
    }
    else if (!string.IsNullOrWhiteSpace(status.LastError))
    {
        Console.WriteLine($"Last error: {status.LastError}");
    }

    string commands = status is null
        ? "start, exit"
        : string.Join(", ", status.AvailableCommands.Append("exit"));

    Console.WriteLine(connected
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

    Console.WriteLine($"Unknown command. Available commands: {commands}.");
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

            Console.Error.WriteLine(
                error?.Detail ?? $"OpenCampfire.App returned HTTP {(int)response.StatusCode}.");
            return;
        }

        if (path == "/api/discord/start")
        {
            OpenCampfireStatusResponse? status =
                await response.Content.ReadFromJsonAsync<OpenCampfireStatusResponse>();

            Console.WriteLine(status?.Connected == true
                ? "Connected to Discord."
                : "Discord connection attempt finished.");
            return;
        }

        OpenCampfireOperationResponse? result =
            await response.Content.ReadFromJsonAsync<OpenCampfireOperationResponse>();
        if (result is not null)
            Console.WriteLine(result.Message);
    }
    catch (HttpRequestException)
    {
        Console.Error.WriteLine("OpenCampfire.App is unavailable. Start the app, then retry.");
    }
}
