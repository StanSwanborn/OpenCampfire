namespace OpenCampfire.Core.Exceptions;

/// <summary>
/// Raised when an operation requires a Discord connection but the persistent
/// [DISCORD] integration setting is disabled, so OpenCampfire must never
/// connect to Discord for this install.
/// </summary>
public sealed class OpenCampfireNotConnectedException()
    : InvalidOperationException("Discord integration is disabled for this OpenCampfire install.")
{
}
