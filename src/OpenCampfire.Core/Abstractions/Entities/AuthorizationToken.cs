using Discord.Social.CSharp.Sdk.Authorization;

namespace OpenCampfire.Core.Abstractions.Entities;

public sealed record AuthorizationToken(string AccessToken, string RefreshToken, AuthorizationTokenType TokenType, DateTimeOffset ExpiresAt, string Scope)
{
    public bool IsValid(DateTimeOffset now, TimeSpan safetyMargin) =>
        !string.IsNullOrWhiteSpace(AccessToken) && ExpiresAt > now.Add(safetyMargin);

    public static AuthorizationToken FromExchange(string accessToken, string refreshToken, AuthorizationTokenType tokenType, int expiresIn, string scope) =>
        new(
            accessToken,
            refreshToken,
            tokenType,
            DateTimeOffset.UtcNow.AddSeconds(Math.Max(0, expiresIn)),
            scope
        );
}