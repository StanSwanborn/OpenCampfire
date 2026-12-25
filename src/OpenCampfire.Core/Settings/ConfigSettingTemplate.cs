namespace OpenCampfire.Core.Settings;

/// <summary>
/// A compile-time declaration of one editable setting. The settings page is
/// rendered dynamically from these templates; nothing about its layout is
/// hardcoded in the page itself.
/// </summary>
/// <param name="Key">
/// The config key in "Section:Setting" form (e.g. "DISCORD:integration").
/// </param>
/// <param name="Type">The value kind the page renders the control for.</param>
/// <param name="Label">Human-readable heading shown on the page.</param>
/// <param name="Description">Short explanation of what the setting does.</param>
/// <param name="Options">
/// Allowed values for <see cref="ConfigSettingType.Enum"/>; null/empty for
/// bool and string settings.
/// </param>
public sealed record ConfigSettingTemplate(
    string Key,
    ConfigSettingType Type,
    string Label,
    string Description,
    IReadOnlyList<string>? Options = null);