using XdgPortal.DBus;

namespace OpenCampfire.Core.Systems.Streaming.Abstractions.Entities;

internal sealed record ScreenCastSession
{
    internal required ScreenCast ScreenCast { get; init; }
    internal required string SessionHandle { get; init; }
}