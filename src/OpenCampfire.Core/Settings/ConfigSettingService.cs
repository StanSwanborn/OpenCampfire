using OpenCampfire.Core.Abstractions.Stores;

namespace OpenCampfire.Core.Settings;

/// <summary>
/// Joins the compile-time settings templates with the live values held by an
/// <see cref="IAppConfigStore"/>, validates incoming edits against the
/// templates, and persists accepted edits. The dynamic settings page and the
/// /api/settings endpoints are both derived from this service, so the page
/// layout is decided at compile time but never statically defined.
/// </summary>
public sealed class ConfigSettingService(
    IAppConfigStore store,
    IConfigSettingTemplateProvider templateProvider)
{
    private readonly object _gate = new();

    /// <summary>
    /// Returns every templated setting paired with its current value.
    /// </summary>
    public IReadOnlyList<ConfigSettingDescriptor> GetDescriptors()
    {
        lock (_gate)
        {
            return
            [
                .. templateProvider.GetTemplates().Select(template => new ConfigSettingDescriptor(
                    template.Key,
                    template.Type,
                    template.Label,
                    template.Description,
                    template.Options,
                    store.GetValue(template.Key)))
            ];
        }
    }

    /// <summary>
    /// Validates <paramref name="value"/> against the template for
    /// <paramref name="key"/> and persists it. Returns false when the key is
    /// not templated or the value does not satisfy the template.
    /// </summary>
    public bool TryUpdate(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(key))
            return false;

        ConfigSettingTemplate? template = templateProvider.GetTemplates()
            .FirstOrDefault(template => template.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

        if (template is null)
            return false;

        if (!IsValid(template, value))
            return false;

        lock (_gate)
            store.SetValue(template.Key, value);

        return true;
    }

    private static bool IsValid(ConfigSettingTemplate template, string value) =>
        template.Type switch
        {
            ConfigSettingType.Bool =>
                value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("false", StringComparison.OrdinalIgnoreCase),
            ConfigSettingType.Enum =>
                template.Options is { Count: > 0 } &&
                template.Options.Any(option => option.Equals(value, StringComparison.OrdinalIgnoreCase)),
            ConfigSettingType.String => value.Length > 0,
            _ => false
        };
}