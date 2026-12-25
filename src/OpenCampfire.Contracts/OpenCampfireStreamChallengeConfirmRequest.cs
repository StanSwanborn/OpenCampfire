namespace OpenCampfire.Contracts;

/// <summary>
/// The client's answer to a stream-start challenge: continue streaming
/// without Discord, or cancel.
/// </summary>
public sealed record OpenCampfireStreamChallengeConfirmRequest(
    string ChallengeId,
    bool Continue
);
