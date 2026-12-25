namespace OpenCampfire.Core.Settings;

/// <summary>
/// Supplies the compile-time settings template that drives the dynamic
/// settings page. The page never hardcodes its fields: it is rendered from
/// whatever templates this provider declares.
/// </summary>
public interface IConfigSettingTemplateProvider
{
    IReadOnlyList<ConfigSettingTemplate> GetTemplates();
}