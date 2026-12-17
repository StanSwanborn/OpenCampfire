using OpenCampfire.Core.Exceptions.Systems;
using OpenCampfire.Core.Systems.Streaming.Abstractions;
using OpenCampfire.Core.Systems.Streaming.Helpers;

namespace OpenCampfire.Core.Systems.Streaming.Services;

public sealed class LinuxStreamingService : IStreamingService
{
    private static XdgPortal.DBus.Session DBusParentSession { get; set; } = null!;

    public LinuxStreamingService()
    {
        if (!OperatingSystem.IsLinux()) // We cannot start the LinuxStreamingService when we are not on Linux.
            throw new UnsupportedOSException($"The {nameof(LinuxStreamingService)} requires Linux with the XDG ScreenCast portal.");
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        Console.WriteLine("Starting Linux streaming service...");
        
        // 0. Create a D-Bus connection to the session bus and connect to it.
        using var dbusConnection = DBusProtocolHelper.CreateDBusConnection();
        await dbusConnection.ConnectAsync();

        Console.WriteLine("Connected to D-Bus!");

        // 1. Create the ScreenCast session.
        var screenCastSession = await DBusProtocolHelper.CreateScreenCastSession(dbusConnection);
        DBusParentSession     = DBusProtocolHelper.CreateParentSession(dbusConnection, screenCastSession);

        try
        {
            // 2. Configure available capture sources.
            await DBusProtocolHelper.ConfigureScreenCastSources(dbusConnection, screenCastSession);

            // 3. Start the session.
            var results = await DBusProtocolHelper.StartSession(dbusConnection, screenCastSession);

            // 4. Initialize PipeWire.
            using var remoteFd = await PipeWireHelper.OpenPipeWireRemote(screenCastSession);
            using var pipeWire = PipeWireHelper.Initialize();            

            // 5. Connect to the PipeWire remote.
            PipeWireHelper.Connect(pipeWire, remoteFd);
        }
        finally
        {
            // Always release the portal session, including when
            // the user cancels or an operation fails.
            await DBusParentSession.CloseAsync();
            Console.WriteLine("Session closed.");
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if(DBusParentSession is null)
        {
            Console.WriteLine("No active session to stop.");
            return;
        }

        Console.WriteLine("Stopping Linux streaming service...");
        await DBusParentSession.CloseAsync();
        Console.WriteLine("Session closed.");
    }
}

