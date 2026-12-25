namespace OpenCampfire.Contracts;

/// <summary>
/// One editable setting as rendered by the dynamic settings page. The page is
/// never statically defined: it is generated from these descriptors, whose
/// layout is decided at compile time by the Core settings templates.
/// </summary>
/// <param name="Key">The config key ("Section:Setting").</param>
/// <param name="Type">The value kind: "bool", "string", or "enum".</param>
/// <param name="Label">Human-readable heading.</param>
/// <param name="Description">What the setting does.</param>
/// <param name="Options">Allowed values for enum settings; null otherwise.</param>
/// <param name="Value">The current value, or null when never set.</param>
public sealed record OpenCampfireSettingDescriptor(
    string Key,
    string Type,
    string Label,
    string Description,
    IReadOnlyList<string>? Options,
    string? Value);