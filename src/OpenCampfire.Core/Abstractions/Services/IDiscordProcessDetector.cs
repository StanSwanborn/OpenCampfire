namespace OpenCampfire.Core.Abstractions.Services;

/// <summary>
/// Detects whether the Discord desktop app is running on the current system.
/// </summary>
[Obsolete("Kept for a future persistent, non-stop Discord integration; the idle-by-design core does not use it yet.")]
public interface IDiscordProcessDetector
{
    /// <summary>
    /// Returns <c>true</c> when a Discord process is currently running.
    /// </summary>
    bool IsDiscordRunning();
}