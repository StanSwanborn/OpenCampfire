namespace OpenCampfire.Core.Settings;

/// <summary>
/// The default, compile-time settings layout for an OpenCampfire install.
/// Each entry declares one editable setting; the settings page and its API
/// validation are derived from these templates.
/// </summary>
public sealed class OpenCampfireConfigSettingTemplates : IConfigSettingTemplateProvider
{
    public IReadOnlyList<ConfigSettingTemplate> GetTemplates() =>
    [
        new(
            Key: "DISCORD:integration",
            Type: ConfigSettingType.Bool,
            Label: "Discord integration",
            Description:
                "When enabled, OpenCampfire connects to Discord when a stream starts. " +
                "When disabled, streaming never touches Discord."),
        new(
            Key: "SAMPLE:logLevel",
            Type: ConfigSettingType.Enum,
            Label: "Sample enum setting",
            Description:
                "Demonstrates the enum control; the settings page renders one " +
                "option per allowed value.",
            Options: ["Debug", "Information", "Warning", "Error"])
    ];
}