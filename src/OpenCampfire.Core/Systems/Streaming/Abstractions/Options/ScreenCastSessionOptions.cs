using Tmds.DBus.Protocol;

namespace OpenCampfire.Core.Systems.Streaming.Abstractions.Options;

internal record ScreenCastSessionOptions : BaseDBusOptions
{
    internal required string SessionHandleToken { get; init; }

    internal override Dictionary<string, VariantValue> ToDictionary()
    {
        var dict = base.ToDictionary();
        dict.Add("session_handle_token", SessionHandleToken);
        return dict;    
    }
}