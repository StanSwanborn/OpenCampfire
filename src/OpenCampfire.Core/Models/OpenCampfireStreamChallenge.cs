namespace OpenCampfire.Core.Models;

/// <summary>
/// Tracks a pending stream-start challenge: the client must confirm that the
/// stream should continue without Discord, or cancel. One challenge is live
/// at a time; issuing a new one supersedes the previous.
/// </summary>
public sealed class OpenCampfireStreamChallengeTracker
{
    private readonly object _gate = new();
    private string? _pendingChallengeId;

    /// <summary>
    /// Registers a new challenge and returns its id. Any previously pending
    /// challenge is superseded.
    /// </summary>
    public string Begin()
    {
        lock (_gate)
            return _pendingChallengeId = Guid.NewGuid().ToString("N");
    }

    /// <summary>
    /// Returns true when <paramref name="challengeId"/> matches the pending
    /// challenge, and resolves it in the same step.
    /// </summary>
    public bool Resolve(string? challengeId)
    {
        lock (_gate)
        {
            if (_pendingChallengeId is null)
                return false;

            if (challengeId is null ||
                !_pendingChallengeId.Equals(challengeId, StringComparison.Ordinal))
                return false;

            _pendingChallengeId = null;
            return true;
        }
    }
}
