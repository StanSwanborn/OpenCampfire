using Tmds.DBus.Protocol;

namespace OpenCampfire.Core.Systems.Streaming.Abstractions.Options;

internal record SelectSourcesOptions : BaseDBusOptions
{
    internal required uint Types { get; init; }
    internal required bool Multiple { get; init; }

    internal override Dictionary<string, VariantValue> ToDictionary()
    {
        var dict = base.ToDictionary();
        dict.Add("types", Types);
        dict.Add("multiple", Multiple);
        return dict;    
    }
}