using OpenCampfire.Core.Systems.Streaming.Helpers;
using Xunit;

public class LinuxStreamingServiceTests
{
    // [Fact]
    // public void TestPipeWireInitialization()
    // {
    //     using var pipeWire = PipeWireHelper.Initialize();
    //     Assert.NotEqual(IntPtr.Zero, pipeWire.MainLoop);
    //     Assert.NotEqual(IntPtr.Zero, pipeWire.Context);
    // }

    [Fact]
    public void TestLinuxStreamingServiceStartAsync()
    {
        // This test is a placeholder. In a real-world scenario, you would mock the DBus connection and related dependencies.
        // For now, we will just assert that the method can be called without throwing exceptions.
        var linuxStreamingService = new OpenCampfire.Core.Systems.Streaming.Services.LinuxStreamingService();
        var task = linuxStreamingService.StartAsync();
        Assert.NotNull(task);
    }
}