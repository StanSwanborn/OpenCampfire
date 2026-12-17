namespace OpenCampfire.Core.Systems.Streaming.Abstractions.Entities;

internal sealed record ProcessedFrame(byte[] Data, int Width, int Height);
