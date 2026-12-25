namespace OpenCampfire.Core.Abstractions.Stores;

/// <summary>
/// Persistent, human-readable key/value state for the app install
/// (an INI-style OpenCampfire.config next to the executable).
/// </summary>
public interface IAppConfigStore
{
    /// <summary>
    /// Gets the value of <paramref name="key"/> ("Section:Setting"), or
    /// <paramref name="defaultValue"/> when the key is not present.
    /// </summary>
    string? GetValue(string key, string? defaultValue = null);

    /// <summary>
    /// Gets whether <paramref name="key"/> was set to a truthy value
    /// ("true"/"1"/"yes" case-insensitive).
    /// </summary>
    bool GetBool(string key, bool defaultValue);

    /// <summary>
    /// Persists a value, creating or updating it on disk.
    /// </summary>
    void SetValue(string key, string value);

    /// <summary>
    /// Enumerates every known key and value, ordered by key.
    /// </summary>
    IReadOnlyDictionary<string, string> GetAll();
}