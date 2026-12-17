using OpenCampfire.Core.Systems.Streaming.Abstractions.Entities;
using OpenCampfire.Core.Systems.Streaming.Helpers;
using PipeWire.NET.Media;
using Xunit;

namespace OpenCampfire.Core.Tests.Systems.Streaming;

public sealed class FrameCropHelperTests
{
    [Fact]
    public void DetermineCrop_UsesBoundsOfNonBlackPixelsForBgrxFrames()
    {
        const int width = 24;
        const int height = 20;
        byte[] pixels = new byte[width * height * 4];

        for (int y = 3; y < 17; y++)
        {
            for (int x = 4; x < 20; x++)
            {
                int offset = (y * width + x) * 4;
                pixels[offset] = 40;
                pixels[offset + 1] = 40;
                pixels[offset + 2] = 40;
            }
        }

        var frame = new CapturedFrame(pixels, width, height, PixelFormat.Bgrx, width * 4);

        VideoRegion crop = FrameCropHelper.DetermineCrop(frame);

        Assert.Equal(4, crop.X);
        Assert.Equal(3, crop.Y);
        Assert.Equal((uint)16, crop.Width);
        Assert.Equal((uint)14, crop.Height);
    }

    [Fact]
    public void DetermineCrop_FallsBackToFullFrameWhenNoBoundsAreDetected()
    {
        const int width = 24;
        const int height = 20;
        var frame = new CapturedFrame(
            new byte[width * height * 4],
            width,
            height,
            PixelFormat.Bgrx,
            width * 4);

        VideoRegion crop = FrameCropHelper.DetermineCrop(frame);

        Assert.Equal(0, crop.X);
        Assert.Equal(0, crop.Y);
        Assert.Equal((uint)width, crop.Width);
        Assert.Equal((uint)height, crop.Height);
    }
}
