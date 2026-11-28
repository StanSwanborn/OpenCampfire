using Tmds.DBus.Protocol;

namespace OpenCampfire.Core.Systems.Streaming.Abstractions.Options;

internal record BaseDBusOptions
{
    internal required string HandleToken { get; init; }

    internal virtual Dictionary<string, VariantValue> ToDictionary() => new()
    {
        ["handle_token"] = HandleToken
    };
}