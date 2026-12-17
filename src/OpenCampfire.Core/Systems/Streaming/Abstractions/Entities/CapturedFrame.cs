using PipeWire.NET.Media;

namespace OpenCampfire.Core.Systems.Streaming.Abstractions.Entities;

internal sealed record CapturedFrame(
    byte[] Pixels,
    int Width,
    int Height,
    PixelFormat Format,
    int Stride);
