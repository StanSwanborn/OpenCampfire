using OpenCampfire.Core.Abstractions.Interfaces;
using Discord.Social.CSharp.Sdk.Authorization;
using OpenCampfire.Core.Abstractions.Entities;
using Discord.Social.CSharp.Sdk.Extensions;
using OpenCampfire.Core.Exceptions;
using Discord.Social.CSharp.Sdk;
using OpenCampfire.Core.Options;

namespace OpenCampfire.Core.Processes.Discord;

public sealed class AuthorizeProcess(DiscordClient discordClient, DiscordOptions discordOptions, IAuthorizationTokenStore tokenStore)
{
    public async Task Execute()
    {
        Console.WriteLine("Authorization process started...");

        var cachedToken = tokenStore.Load();

        // When the token is still valid, we can immediately apply it and complete the authorization process.
        if (cachedToken?.IsValid(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5)) == true)
        {
            Console.WriteLine("OAuth Token found in localstore is still valid, trying to apply...");
            ApplyToken(
                cachedToken, 
                onSuccess: () => Console.WriteLine("Token applied successfully! Authorized ✓"), 
                onFailure: TryRefreshOrReAuthorizeOAuth
            );

            return;
        }

        // The token was no longer valid, we need to either refresh it or restart the OAuth process.
        TryRefreshOrReAuthorizeOAuth();
    }

    /// <summary>
    /// Attempts to refresh the cached token. If the refresh fails, the OAuth process is restarted.
    /// </summary>
    private void TryRefreshOrReAuthorizeOAuth()
    {
        void ReauthorizeOAuth()
        {
            tokenStore.Clear();
            AuthorizeUsingOAuth();
        }

        void RefreshTokenCallBack(ClientResult result, string accessToken, string refreshToken, AuthorizationTokenType tokenType, int expiresIn, string scope)
        {
            using (result)
            {
                if (result.Successful && !string.IsNullOrWhiteSpace(accessToken))
                {
                    Console.WriteLine("Successfully refreshed access token with refresh token...");

                    SaveAndApplyToken(
                        AuthorizationToken.FromExchange(
                            accessToken,
                            refreshToken,
                            tokenType,
                            expiresIn,
                            scope
                        )
                    );

                    return;
                }
            }

            // RefreshToken failed, clear the token store and start the authorization process again.
            ReauthorizeOAuth();
        }

        Console.WriteLine("OAuth Token found in localstore was no longer valid, refreshing access with refresh token...");
        var cachedToken = tokenStore.Load()!;

        if(cachedToken == null)
        {            
            ReauthorizeOAuth(); // We can immediately reauth, considering the cachedToken is NULL.
        }
        else
        {
            discordClient.RefreshToken(discordOptions.ApplicationId, cachedToken!.RefreshToken, RefreshTokenCallBack);
        }
    }

    /// <summary>
    /// Saves the given token to the token store and applies it to the Discord client.
    /// On failure, the token store is cleared and the OAuth process is restarted.
    /// </summary>
    /// <param name="token"></param>
    private void SaveAndApplyToken(AuthorizationToken token)
    {
        void OnSuccess() 
        {
            Console.WriteLine("Saving token in localstore...");
            tokenStore.Save(token);
        }

        void OnFailure() 
        {
            Console.WriteLine("Clearing localstore and falling back to new OAuth authorization on Discord account...");
            tokenStore.Clear();
            AuthorizeUsingOAuth();
        }

        ApplyToken(token, OnSuccess, OnFailure);
    }

    /// <summary>
    /// Applies the given token to the Discord client.
    /// </summary>
    /// <param name="token"></param>
    /// <param name="onSuccess"></param>
    /// <param name="onFailure"></param>
    private void ApplyToken(AuthorizationToken token, Action onSuccess, Action onFailure)
    {
        void UpdateTokenCallback(ClientResult result)
        {
            using (result)
            {
                if (result.Successful)
                {   
                    Console.WriteLine("Successfully updated token! ✓");
                    onSuccess();
                    return;
                }
            }

            Console.WriteLine("Failed to apply token...");
            onFailure();
        }

        discordClient.UpdateToken(token.TokenType, token.AccessToken, UpdateTokenCallback);
    }

    private void AuthorizeUsingOAuth()
    {
        void GetTokenCallback(ClientResult result, string accessToken, string refreshToken, AuthorizationTokenType tokenType, int expiresIn, string scope)
        {
            using (result)
                if (!result.Successful || string.IsNullOrWhiteSpace(accessToken))
                    throw new OAuthFailedException();

            Console.WriteLine("Successfully authorized OpenCampfire on Discord account ✓");

            SaveAndApplyToken(
                AuthorizationToken.FromExchange(
                    accessToken,
                    refreshToken,
                    tokenType,
                    expiresIn,
                    scope
                )
            );
        }
        Console.WriteLine("Attempting new OAuth authorization on Discord account...");

        var codeVerifier    = discordClient.CreateAuthorizationCodeVerifier();
        var authArgs        = new AuthorizationArgs();

        authArgs.SetClientId(discordOptions.ApplicationId);
        authArgs.SetScopes(DiscordClientExtensions.GetDefaultPresenceScopes());
        authArgs.SetCodeChallenge(codeVerifier.Challenge());

        discordClient.Authorize(authArgs, (result, code, redirectUri) =>
        {
            using (result) if (!result.Successful) throw new OAuthFailedException();
            discordClient.GetToken(discordOptions.ApplicationId, code, codeVerifier.Verifier, redirectUri, GetTokenCallback);
        });
    }
}