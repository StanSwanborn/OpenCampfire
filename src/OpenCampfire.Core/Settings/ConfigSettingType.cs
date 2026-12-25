namespace OpenCampfire.Core.Settings;

/// <summary>
/// The value kinds a settings-page entry can render and validate.
/// </summary>
public enum ConfigSettingType
{
    /// <summary>true/false toggle.</summary>
    Bool,

    /// <summary>Free-form text.</summary>
    String,

    /// <summary>One of a fixed set of named options.</summary>
    Enum
}