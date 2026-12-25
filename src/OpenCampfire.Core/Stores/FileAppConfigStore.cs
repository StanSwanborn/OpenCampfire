using System.Text;
using OpenCampfire.Core.Abstractions.Stores;

namespace OpenCampfire.Core.Stores;

/// <summary>
/// An INI-style OpenCampfire.config file next to the app executable, with
/// human-readable sections:
/// [DISCORD]
/// integration = true
/// </summary>
public sealed class FileAppConfigStore : IAppConfigStore
{
    private const string ConfigFileName = "OpenCampfire.config";

    private readonly string _filePath;
    private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);

    public FileAppConfigStore()
        : this(Path.Combine(AppContext.BaseDirectory, ConfigFileName))
    {
    }

    public FileAppConfigStore(string filePath)
    {
        _filePath = filePath;
        Load();
    }

    public string? GetValue(string key, string? defaultValue = null)
    {
        lock (_values)
        {
            return _values.TryGetValue(key, out string? value) ? value : defaultValue;
        }
    }

    public bool GetBool(string key, bool defaultValue)
    {
        string? value = GetValue(key);

        return value is null
            ? defaultValue
            : value.Equals("true", StringComparison.OrdinalIgnoreCase)
                || value.Equals("1", StringComparison.OrdinalIgnoreCase)
                || value.Equals("yes", StringComparison.OrdinalIgnoreCase);
    }

    public void SetValue(string key, string value)
    {
        lock (_values)
        {
            _values[key] = value;
            Save();
        }
    }

    public IReadOnlyDictionary<string, string> GetAll()
    {
        lock (_values)
            return new Dictionary<string, string>(_values, StringComparer.OrdinalIgnoreCase);
    }

    private void Load()
    {
        if (!File.Exists(_filePath))
            return;

        string section = string.Empty;

        foreach (string rawLine in File.ReadAllLines(_filePath))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith(';'))
                continue;

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line[1..^1].Trim();
                continue;
            }

            int separator = line.IndexOf('=');
            if (separator <= 0)
                continue;

            string setting = line[..separator].Trim();
            string value = line[(separator + 1)..].Trim();

            _values[string.IsNullOrEmpty(section) ? setting : $"{section}:{setting}"] = value;
        }
    }

    private void Save()
    {
        var builder = new StringBuilder();

        foreach ((string key, string value) in _values.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
        {
            int separator = key.IndexOf(':');
            string section = separator < 0 ? string.Empty : key[..separator];
            string setting = separator < 0 ? key : key[(separator + 1)..];

            if (separator < 0)
            {
                builder.AppendLine($"{setting} = {value}");
            }
            else
            {
                if (builder.Length > 0)
                    builder.AppendLine();
                builder.AppendLine($"[{section}]");
                builder.AppendLine($"{setting} = {value}");
            }
        }

        File.WriteAllText(_filePath, builder.ToString());
    }
}
