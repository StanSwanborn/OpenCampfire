using System.Runtime.InteropServices;

namespace OpenCampfire.Core.Systems.Streaming.Natives;

internal static class PipeWireNative
{
    private const string Library = "libpipewire-0.3.so.0";

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pw_init(
        IntPtr argc,
        IntPtr argv);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pw_deinit();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr pw_main_loop_new(
        IntPtr properties);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr pw_main_loop_get_loop(
        IntPtr mainLoop);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pw_main_loop_destroy(
        IntPtr mainLoop);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr pw_context_new(
        IntPtr mainLoop,
        IntPtr properties,
        UIntPtr userDataSize);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pw_context_destroy(
        IntPtr context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr pw_context_connect_fd(
        IntPtr context,
        int fd,
        IntPtr properties,
        UIntPtr userDataSize);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pw_core_disconnect(
        IntPtr core);
}