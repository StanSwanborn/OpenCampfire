using OpenCampfire.Core.Systems.Streaming.Abstractions.Entities;
using OpenCampfire.Core.Systems.Streaming.Natives;
using OpenCampfire.Core.Systems.Streaming.Runtimes;
using System.Runtime.InteropServices;
using Tmds.DBus.Protocol;

namespace OpenCampfire.Core.Systems.Streaming.Helpers;

internal static class PipeWireHelper
{
    public static async Task<SafeHandle> OpenPipeWireRemote(ScreenCastSession screenCastSession)
    {
        var options = new Dictionary<string, VariantValue>();

        var remoteFd = await screenCastSession.ScreenCast.OpenPipeWireRemoteAsync(
            screenCastSession.SessionHandle,
            options
        );

        if (remoteFd.IsInvalid || remoteFd.IsClosed)
            throw new Exception("Failed to obtain PipeWire remote file descriptor.");

        Console.WriteLine("Successfully obtained PipeWire remote FD!");

        return remoteFd;
    }

    public static PipeWireRuntime Initialize()
    {
        Console.WriteLine("Initializing PipeWire...");

        // 1. Initialize PipeWire.
        PipeWireNative.pw_init(IntPtr.Zero, IntPtr.Zero);

        IntPtr mainLoop = IntPtr.Zero;
        IntPtr context = IntPtr.Zero;

        try
        {
            // 2. Create the main loop.
            mainLoop = PipeWireNative.pw_main_loop_new(IntPtr.Zero);

            if (mainLoop == IntPtr.Zero)
                throw new Exception("Failed to create PipeWire main loop.");

            // 3. Retrieve the underlying PipeWire loop.
            var loop = PipeWireNative.pw_main_loop_get_loop(mainLoop);

            if (loop == IntPtr.Zero)
                throw new Exception("Failed to retrieve PipeWire loop.");

            // 4. Create the PipeWire context.
            context = PipeWireNative.pw_context_new(
                loop,
                IntPtr.Zero,
                UIntPtr.Zero
            );

            if (context == IntPtr.Zero)
                throw new Exception("Failed to create PipeWire context.");

            Console.WriteLine("PipeWire initialized successfully!");

            return new PipeWireRuntime(mainLoop, context);
        }
        catch
        {
            // Clean up partially initialized resources.
            if (context != IntPtr.Zero)
                PipeWireNative.pw_context_destroy(context);

            if (mainLoop != IntPtr.Zero)
                PipeWireNative.pw_main_loop_destroy(mainLoop);

            PipeWireNative.pw_deinit();

            throw;
        }
    }

    public static void Connect(PipeWireRuntime runtime, SafeHandle remoteFd)
    {
        Console.WriteLine("Connecting to PipeWire...");

        if (remoteFd.IsInvalid || remoteFd.IsClosed)
            throw new ArgumentException("Invalid PipeWire remote FD.", nameof(remoteFd));

        // Get the native file descriptor.
        var fd = remoteFd.DangerousGetHandle().ToInt32();

        // Connect to the PipeWire remote.
        var core = PipeWireNative.pw_context_connect_fd(
            runtime.Context,
            fd,
            IntPtr.Zero,
            UIntPtr.Zero
        );

        // PipeWire now owns the FD, even if connection creation failed.
        remoteFd.SetHandleAsInvalid();

        if (core == IntPtr.Zero)
            throw new Exception("Failed to connect to PipeWire.");

        // Retain the core for proper disposal.
        runtime.SetCore(core);

        Console.WriteLine("PipeWire core connection created successfully!");
    }
}