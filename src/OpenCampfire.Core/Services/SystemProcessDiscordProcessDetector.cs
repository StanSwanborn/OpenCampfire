using System.Diagnostics;
using OpenCampfire.Core.Abstractions.Services;

namespace OpenCampfire.Core.Services;

/// <summary>
/// Detects the Discord desktop app by enumerating processes on the current OS.
/// </summary>
[Obsolete("Kept for a future persistent, non-stop Discord integration; the idle-by-design core does not use it yet.")]
internal sealed class SystemProcessDiscordProcessDetector : IDiscordProcessDetector
{
    // Linux: "discord"; Windows: "Discord" or "Discord.exe" (also "Update.exe" for the Squirrel updater).
    private static readonly string[] DiscordProcessNames = OperatingSystem.IsWindows()
        ? ["Discord", "Update"]
        : ["discord"];

    public bool IsDiscordRunning()
    {
        try
        {
            return Process.GetProcesses().Any(process =>
            {
                string name = process.ProcessName;
                return DiscordProcessNames.Contains(name, StringComparer.OrdinalIgnoreCase);
            });
        }
        catch
        {
            return false;
        }
    }
}