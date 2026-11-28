using System.Runtime.InteropServices;
using OpenCampfire.Core.Systems.Streaming.Abstractions.Entities;
using OpenCampfire.Core.Systems.Streaming.Abstractions.Options;
using Tmds.DBus.Protocol;
using XdgPortal.DBus;

namespace OpenCampfire.Core.Systems.Streaming.Helpers;

internal static class DBusProtocolHelper
{
    const string Destination = "org.freedesktop.portal.Desktop";
    const string PortalPath = "/org/freedesktop/portal/desktop";

    /// <summary>
    /// Creates a new D-Bus connection to the session bus.
    /// </summary>
    /// <returns>DBusConnection</returns>
    /// <exception cref="Exception">Thrown when no session bus is available.</exception>
    public static DBusConnection CreateDBusConnection() => new (DBusAddress.Session ?? throw new Exception("No session bus"));

    /// <summary>
    /// Consumes the D-Bus connection and creates a new ScreenCast session on it.
    /// </summary>
    /// <param name="connection"></param>
    /// <returns>The newly created ScreenCast session.</returns>
    public static async Task<ScreenCastSession> CreateScreenCastSession(DBusConnection connection)
    {
        var screenCast               = new ScreenCast(connection, Destination, PortalPath);
        var screenCastSessionOptions = new ScreenCastSessionOptions()
        {
            HandleToken         = Guid.NewGuid().ToString("N"),
            SessionHandleToken  = Guid.NewGuid().ToString("N")
        };

        var (Response, Results) = await SendPortalRequestAsync(
            connection, 
            screenCastSessionOptions.HandleToken!, 
            async () => (
                    await screenCast.CreateSessionAsync(
                        screenCastSessionOptions.ToDictionary()
                    )
                ).ToString()
            ).ConfigureAwait(false);

        if (Response != 0)
            throw new Exception($"CreateSession failed: {Response}");

        var sessionHandle = Results["session_handle"].GetString();

        Console.WriteLine($"Session created: {sessionHandle}");
        return new ScreenCastSession
        {
            ScreenCast      = screenCast,
            SessionHandle   = sessionHandle
        };
    }

    /// <summary>
    /// Creates a new DBus Session object from the given D-Bus connection and session handle.
    /// </summary>
    /// <param name="connection"></param>
    /// <param name="sessionHandle"></param>
    /// <returns></returns>
    public static Session CreateParentSession(DBusConnection connection, ScreenCastSession screenCastSession) => 
        new (connection, Destination, screenCastSession.SessionHandle);

    public static async Task ConfigureScreenCastSources(DBusConnection dbusConnection, ScreenCastSession screenCastSession)
    {
        var selectOptions = new SelectSourcesOptions() 
        {
            HandleToken = Guid.NewGuid().ToString("N"),
            Types       = (uint)3,
            Multiple    = false
        };

        Console.WriteLine("Configuring capture sources...");
        var selectResponse = await SendPortalRequestAsync(
                dbusConnection,
                selectOptions.HandleToken!,
                async () => (
                        await screenCastSession.ScreenCast.SelectSourcesAsync(
                            screenCastSession.SessionHandle, selectOptions.ToDictionary()
                        )
                    ).ToString()
                )
            .ConfigureAwait(false);

        if (selectResponse.Response != 0)
            throw new Exception($"SelectSources failed: {selectResponse.Response}");

        Console.WriteLine("Capture sources configured!");
    }

    public static async Task<Dictionary<string, VariantValue>> StartSession(DBusConnection dbusConnection,ScreenCastSession screenCastSession)
    {
        var startOptions = new BaseDBusOptions()
        {
            HandleToken = Guid.NewGuid().ToString("N")
        };

        Console.WriteLine("Waiting for screen selection...");

        var (Response, Results) = await SendPortalRequestAsync(
            dbusConnection,
            startOptions.HandleToken!,
            async () => (
                await screenCastSession.ScreenCast.StartAsync(
                    screenCastSession.SessionHandle,
                    "",
                    startOptions.ToDictionary()
                )
            ).ToString()
        );

        if (Response != 0)
            throw new Exception($"Start failed: {Response}");

        Console.WriteLine("Screen capture authorized!");

        return Results;
    }

    /*
        ===================== PRIVATE METHODS =====================
    */
    /// <summary>
    /// Sends a request to the portal and waits for the asynchronous response signal.
    /// </summary>
    /// <param name="connection"></param>
    /// <param name="handleToken"></param>
    /// <param name="sendRequest"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    private static async Task<(uint Response,Dictionary<string, VariantValue> Results)> SendPortalRequestAsync(
            DBusConnection connection, string handleToken, Func<Task<string>> sendRequest
        )
    {
        var senderName = connection.UniqueName!.TrimStart(':').Replace('.', '_');

        // Predict the Request object path using our unique connection name
        // and the handle token supplied in the request options.
        var requestPath = $"{PortalPath}/request/{senderName}/{handleToken}";

        var request = new Request(connection, Destination, requestPath);

        // Portal methods return a Request handle immediately.
        // Their actual results arrive later through the Response signal.
        var responseTask = new TaskCompletionSource<(uint Response, Dictionary<string, VariantValue> Results)>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        // Subscribe BEFORE sending the method call to avoid missing the signal.
        using var subscription = await request.WatchResponseAsync(
            response => responseTask.TrySetResult(response)
        );

        // Execute the actual D-Bus method.
        var returnedPath = await sendRequest();

        if (returnedPath != requestPath)
            throw new Exception($"Unexpected request path: {returnedPath}");

        // Wait for the asynchronous Response signal.
        return await responseTask.Task.WaitAsync(TimeSpan.FromMinutes(2));
    }
}