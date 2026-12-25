namespace OpenCampfire.Core.Exceptions;

/// <summary>
/// Raised when a stream-start request cannot proceed with a Discord
/// connection because the connection failed. The control API turns this into
/// an HTTP 409 challenge, asking the client to confirm that streaming should
/// continue without Discord or cancel.
/// </summary>
public sealed class OpenCampfireStreamChallengeException(string message, Exception innerException)
    : Exception(message, innerException)
{
    public string ChallengeId { get; init; } = Guid.NewGuid().ToString("N");
}
