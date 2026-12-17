using OpenCampfire.Core.Systems.Streaming.Abstractions.Entities;
using PipeWire.NET.Media;

namespace OpenCampfire.Core.Systems.Streaming.Runtimes;

internal sealed class LatestFrameBuffer
{
    private readonly object gate = new();
    private CapturedFrame? latest;

    public TaskCompletionSource<CapturedFrame> FirstFrame { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void OnFrame(PipeWireVideoCapture sender, VideoFrame frame)
    {
        try
        {
            if (frame.Format is not PixelFormat.Bgra and not PixelFormat.Bgrx)
                throw new NotSupportedException($"Unsupported PipeWire pixel format: {frame.Format}");

            int rowBytes = checked(frame.Width * 4);

            if (frame.Stride < rowBytes ||
                frame.Pixels.Length < checked(frame.Stride * frame.Height))
                throw new InvalidDataException("Unexpected PipeWire frame memory layout.");

            var packed = new byte[checked(rowBytes * frame.Height)];

            for (int y = 0; y < frame.Height; y++)
            {
                frame.Pixels.Slice(y * frame.Stride, rowBytes)
                    .CopyTo(packed.AsSpan(y * rowBytes, rowBytes));
            }

            var captured = new CapturedFrame(
                packed,
                frame.Width,
                frame.Height,
                frame.Format,
                rowBytes);

            lock (gate)
                latest = captured;

            FirstFrame.TrySetResult(captured);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Capture frame rejected: {exception}");
            FirstFrame.TrySetException(exception);
        }
    }

    public CapturedFrame? GetLatest()
    {
        lock (gate)
            return latest;
    }
}
