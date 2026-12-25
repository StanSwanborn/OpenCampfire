namespace OpenCampfire.Core.Settings;

/// <summary>
/// A settings template paired with its current value, as served by the
/// control API and rendered by the dynamic settings page.
/// </summary>
/// <param name="Key">The config key ("Section:Setting").</param>
/// <param name="Type">The value kind.</param>
/// <param name="Label">Human-readable heading.</param>
/// <param name="Description">What the setting does.</param>
/// <param name="Options">Allowed values for enum settings; null otherwise.</param>
/// <param name="Value">The current value, or null when never set.</param>
public sealed record ConfigSettingDescriptor(
    string Key,
    ConfigSettingType Type,
    string Label,
    string Description,
    IReadOnlyList<string>? Options,
    string? Value);