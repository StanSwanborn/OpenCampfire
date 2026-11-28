using OpenCampfire.Core.Systems.Streaming.Natives;

namespace OpenCampfire.Core.Systems.Streaming.Runtimes;

internal sealed class PipeWireRuntime : IDisposable
{
    internal IntPtr MainLoop { get; }
    internal IntPtr Context { get; }
    internal IntPtr Core { get; private set; }

    private bool _disposed;

    internal PipeWireRuntime(IntPtr mainLoop, IntPtr context)
    {
        MainLoop = mainLoop;
        Context = context;
    }

    internal void SetCore(IntPtr core)
    {
        Core = core;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        // 1. Disconnect the PipeWire core.
        if (Core != IntPtr.Zero)
            PipeWireNative.pw_core_disconnect(Core);

        // 2. Destroy the context.
        PipeWireNative.pw_context_destroy(Context);

        // 3. Destroy the main loop.
        PipeWireNative.pw_main_loop_destroy(MainLoop);

        // 4. Release global PipeWire initialization.
        PipeWireNative.pw_deinit();

        Console.WriteLine("PipeWire runtime disposed.");
    }
}