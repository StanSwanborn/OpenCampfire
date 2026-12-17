using OpenCampfire.Core.Systems.Streaming.Abstractions.Entities;
using PipeWire.NET.Media;

namespace OpenCampfire.Core.Systems.Streaming.Helpers;

internal static class FrameCropHelper
{
    private const byte BlackThreshold = 16;

    public static VideoRegion DetermineCrop(CapturedFrame frame)
    {
        VideoRegion? alphaBounds = null;

        if (frame.Format == PixelFormat.Bgra)
        {
            var analysis = DetectAlphaBounds(frame);
            alphaBounds = analysis.Bounds;

            Console.WriteLine(
                $"Alpha detector: bounds={FormatBounds(alphaBounds)}, transparent={analysis.TransparentPixels:N0}/{analysis.TotalPixels:N0}, " +
                $"alpha range={analysis.MinAlpha}-{analysis.MaxAlpha}");
        }

        var rgbBounds = DetectNonBlackBounds(frame, BlackThreshold);
        Console.WriteLine($"RGB detector:   bounds={FormatBounds(rgbBounds)} (threshold {BlackThreshold})");

        if (frame.Format == PixelFormat.Bgra)
            return SelectLargestCrop(frame, alphaBounds, rgbBounds);

        if (rgbBounds is null)
        {
            AppendCropLog("BGRX: RGB detection found no valid bounds. Falling back to full frame.");
            Console.WriteLine("No RGB bounds; using full frame.");
            return GetFullBounds(frame);
        }

        Console.WriteLine("Using RGB-detected bounds (BGRX; alpha ignored).");
        return rgbBounds.Value;
    }

    private static VideoRegion SelectLargestCrop(
        CapturedFrame frame,
        VideoRegion? alphaBounds,
        VideoRegion? rgbBounds)
    {
        if (alphaBounds is not { } alpha)
        {
            if (rgbBounds is not { } rgbOnly)
            {
                AppendCropLog("BGRA: Neither detector found valid bounds. Falling back to full frame.");
                return GetFullBounds(frame);
            }

            AppendCropLog($"BGRA discrepancy: alpha found no bounds; RGB found {FormatBounds(rgbOnly)}. Using RGB.");
            return rgbOnly;
        }

        if (rgbBounds is not { } rgb)
        {
            AppendCropLog($"BGRA discrepancy: RGB found no bounds; alpha found {FormatBounds(alpha)}. Using alpha.");
            return alpha;
        }

        if (!BoundsEqual(alpha, rgb))
        {
            long alphaArea = GetArea(alpha);
            long rgbArea = GetArea(rgb);
            var selected = alphaArea >= rgbArea ? alpha : rgb;

            AppendCropLog(
                "BGRA discrepancy detected.\n" +
                $"Alpha: {FormatBounds(alphaBounds)} (area {alphaArea:N0})\n" +
                $"RGB:   {FormatBounds(rgbBounds)} (area {rgbArea:N0})\n" +
                $"Selected: {FormatBounds(selected)} (largest area {GetArea(selected):N0})");

            Console.WriteLine($"Detector disagreement; selected largest bounds: {FormatBounds(selected)}");
            return selected;
        }

        Console.WriteLine("Alpha and RGB detectors agree.");
        return alpha;
    }

    private static AlphaAnalysis DetectAlphaBounds(CapturedFrame frame)
    {
        if (frame.Format != PixelFormat.Bgra)
            throw new NotSupportedException("Alpha detection requires BGRA.");

        int minX = frame.Width, minY = frame.Height, maxX = -1, maxY = -1;
        byte minAlpha = byte.MaxValue, maxAlpha = byte.MinValue;
        long transparent = 0, total = (long)frame.Width * frame.Height;

        for (int y = 0; y < frame.Height; y++)
        {
            int rowOffset = y * frame.Stride;

            for (int x = 0; x < frame.Width; x++)
            {
                byte alpha = frame.Pixels[rowOffset + x * 4 + 3];
                minAlpha = Math.Min(minAlpha, alpha);
                maxAlpha = Math.Max(maxAlpha, alpha);

                if (alpha == 0)
                {
                    transparent++;
                    continue;
                }

                minX = Math.Min(minX, x);
                minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x);
                maxY = Math.Max(maxY, y);
            }
        }

        if (transparent == 0 || maxX < 0 || maxY < 0)
            return new AlphaAnalysis(null, transparent, total, minAlpha, maxAlpha);

        return new AlphaAnalysis(
            new VideoRegion(minX, minY, (uint)(maxX - minX + 1), (uint)(maxY - minY + 1)),
            transparent,
            total,
            minAlpha,
            maxAlpha);
    }

    private static VideoRegion? DetectNonBlackBounds(CapturedFrame frame, byte threshold)
    {
        var columns = new int[frame.Width];
        var rows = new int[frame.Height];

        for (int y = 0; y < frame.Height; y++)
        {
            int rowOffset = y * frame.Stride;

            for (int x = 0; x < frame.Width; x++)
            {
                int offset = rowOffset + x * 4;
                byte blue = frame.Pixels[offset];
                byte green = frame.Pixels[offset + 1];
                byte red = frame.Pixels[offset + 2];

                if (red <= threshold && green <= threshold && blue <= threshold)
                    continue;

                columns[x]++;
                rows[y]++;
            }
        }

        const int minimumPixelsPerAxis = 8;
        int minX = Array.FindIndex(columns, count => count >= minimumPixelsPerAxis);
        int maxX = Array.FindLastIndex(columns, count => count >= minimumPixelsPerAxis);
        int minY = Array.FindIndex(rows, count => count >= minimumPixelsPerAxis);
        int maxY = Array.FindLastIndex(rows, count => count >= minimumPixelsPerAxis);

        if (minX < 0 || maxX < 0 || minY < 0 || maxY < 0)
            return null;

        return new VideoRegion(minX, minY, (uint)(maxX - minX + 1), (uint)(maxY - minY + 1));
    }

    private static VideoRegion GetFullBounds(CapturedFrame frame) =>
        new(0, 0, (uint)frame.Width, (uint)frame.Height);

    private static long GetArea(VideoRegion bounds) =>
        (long)bounds.Width * bounds.Height;

    private static bool BoundsEqual(VideoRegion first, VideoRegion second) =>
        first.X == second.X &&
        first.Y == second.Y &&
        first.Width == second.Width &&
        first.Height == second.Height;

    private static string FormatBounds(VideoRegion? bounds) =>
        bounds is null
            ? "None"
            : $"X={bounds.Value.X}, Y={bounds.Value.Y}, {bounds.Value.Width}x{bounds.Value.Height}";

    private static string GetCropLogPath()
    {
        string basePath = Environment.GetEnvironmentVariable("XDG_STATE_HOME")
            ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".local",
                "state");

        return Path.Combine(basePath, "OpenCampfire", "crop-detection.log");
    }

    private static void AppendCropLog(string message)
    {
        string path = GetCropLogPath();

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.AppendAllText(
                path,
                $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}]\n{message}\n\n");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"WARNING: Could not write crop log: {exception.Message}");
        }
    }

    private sealed record AlphaAnalysis(
        VideoRegion? Bounds,
        long TransparentPixels,
        long TotalPixels,
        byte MinAlpha,
        byte MaxAlpha);
}
