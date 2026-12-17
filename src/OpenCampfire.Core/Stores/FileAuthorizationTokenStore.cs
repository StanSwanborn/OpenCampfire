using OpenCampfire.Core.Abstractions.Interfaces;
using OpenCampfire.Core.Abstractions.Entities;
using Microsoft.Extensions.Options;
using OpenCampfire.Core.Options;
using System.Text.Json;

namespace OpenCampfire.Core.Stores;

public sealed class FileAuthorizationTokenStore : IAuthorizationTokenStore
{
    private readonly string _filePath;
    private AuthorizationToken? deserializedToken;

    public FileAuthorizationTokenStore(IOptions<DiscordOptions> options)
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OpenCampfire"
        );

        _filePath = Path.Combine(directory, $"discord-{options.Value.ApplicationId}.json");
    }

    public AuthorizationToken? Load()
    {
        try
        {
            if (!File.Exists(_filePath))
                return null;

            if(deserializedToken == null)
                deserializedToken = JsonSerializer.Deserialize<AuthorizationToken>(File.ReadAllText(_filePath));

            return deserializedToken;
        }
        catch (IOException)
        {
            throw;
        }
        catch (JsonException)
        {
            throw; // TODO: Evaluate necessity, or maybe we should just throw a custom exception.
        }
    }

    public void Save(AuthorizationToken token)
    {
        var directory = Path.GetDirectoryName(_filePath)!;

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var temporaryPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(token));
        RestrictToCurrentUser(temporaryPath);
        File.Move(temporaryPath, _filePath, overwrite: true);
        RestrictToCurrentUser(_filePath);
    }

    public void Clear()
    {
        if (File.Exists(_filePath))
            File.Delete(_filePath);
            
        this.deserializedToken = null;
    }

    private static void RestrictToCurrentUser(string path)
    {
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
}