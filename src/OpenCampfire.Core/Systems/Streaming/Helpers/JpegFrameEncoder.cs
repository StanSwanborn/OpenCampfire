using OpenCampfire.Core.Systems.Streaming.Abstractions.Entities;
using PipeWire.NET.Media;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;

namespace OpenCampfire.Core.Systems.Streaming.Helpers;

internal static class JpegFrameEncoder
{
    public static async ValueTask<ProcessedFrame> EncodeAsync(
        CapturedFrame frame,
        VideoRegion crop,
        int quality,
        CancellationToken cancellationToken)
    {
        int width = checked((int)crop.Width);
        int height = checked((int)crop.Height);
        byte[] pixels = CropFrame(frame, crop, width, height);

        if (frame.Format == PixelFormat.Bgrx)
        {
            for (int i = 3; i < pixels.Length; i += 4)
                pixels[i] = 255;
        }

        using Image<Bgra32> image = Image.LoadPixelData<Bgra32>(pixels, width, height);
        await using var output = new MemoryStream();

        await image.SaveAsJpegAsync(
            output,
            new JpegEncoder { Quality = quality },
            cancellationToken);

        return new ProcessedFrame(output.ToArray(), width, height);
    }

    private static byte[] CropFrame(
        CapturedFrame frame,
        VideoRegion crop,
        int width,
        int height)
    {
        int x = crop.X;
        int y = crop.Y;

        if (x < 0 || y < 0 || width <= 0 || height <= 0 ||
            (long)x + width > frame.Width || (long)y + height > frame.Height)
        {
            throw new InvalidDataException(
                $"Invalid crop {x},{y} {width}x{height} for {frame.Width}x{frame.Height}");
        }

        int rowBytes = checked(width * 4);
        var result = new byte[checked(rowBytes * height)];

        for (int row = 0; row < height; row++)
        {
            frame.Pixels.AsSpan(
                checked((y + row) * frame.Stride + x * 4),
                rowBytes)
                .CopyTo(result.AsSpan(row * rowBytes, rowBytes));
        }

        return result;
    }
}
