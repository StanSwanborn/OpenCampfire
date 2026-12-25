namespace OpenCampfire.Contracts;

/// <summary>
/// The HTTP 409 challenge returned when a stream start cannot reach Discord.
/// The client must confirm whether to continue streaming without Discord.
/// </summary>
public sealed record OpenCampfireStreamChallengeResponse(
    string ChallengeId,
    string Detail
);
