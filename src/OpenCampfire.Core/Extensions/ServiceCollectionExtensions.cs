using Microsoft.Extensions.DependencyInjection;
using OpenCampfire.Core.Abstractions.Services;
using OpenCampfire.Core.Abstractions.Stores;
using Microsoft.Extensions.Configuration;
using OpenCampfire.Core.Abstractions;
using OpenCampfire.Core.Models;
using OpenCampfire.Core.Services;
using OpenCampfire.Core.Settings;
using Discord.Social.CSharp.Sdk;
using OpenCampfire.Core.Options;
using OpenCampfire.Core.Stores;

namespace OpenCampfire.Core.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddOpenCampfireCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IAppConfigStore, FileAppConfigStore>();
        services.AddSingleton<IConfigSettingTemplateProvider, OpenCampfireConfigSettingTemplates>();
        services.AddSingleton<ConfigSettingService>();
        services.AddSingleton<OpenCampfireStreamChallengeTracker>();

        services.AddOptions<DiscordOptions>()
            .Bind(configuration.GetSection(DiscordOptions.SectionName))
            .Validate(options => options.ApplicationId != 0, "A Discord application ID must be configured.")
            .ValidateOnStart();

        services.AddOptions<NATOptions>()
            .Bind(configuration.GetSection(NATOptions.SectionName))
            .Validate(options => options.NATServers is { Count: > 0 }, "At least one NAT server must be configured.")
            .ValidateOnStart();

        services.AddOptions<StreamingOptions>()
            .Bind(configuration.GetSection(StreamingOptions.SectionName))
            .Validate(
                options => Uri.TryCreate(options.WatchBaseUrl, UriKind.Absolute, out Uri? uri)
                    && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps),
                "The stream watch base URL must be an absolute HTTP or HTTPS URL.")
            .ValidateOnStart();

        services.AddSingleton<DiscordClient>();
        services.AddSingleton<IAuthorizationTokenStore, FileAuthorizationTokenStore>();
        services.AddSingleton<IDiscordProcessDetector, SystemProcessDiscordProcessDetector>();
        services.AddSingleton<IDiscordService, DiscordService>();
        services.AddSingleton<IStreamingService, StreamingService>();
        services.AddSingleton<IOpenCampfire>(serviceProvider => 
            new OpenCampfire(
                serviceProvider.GetRequiredService<IDiscordService>,
                serviceProvider.GetRequiredService<IStreamingService>,
                serviceProvider.GetRequiredService<IDiscordProcessDetector>(),
                serviceProvider.GetRequiredService<IAppConfigStore>(),
                serviceProvider.GetRequiredService<OpenCampfireStreamChallengeTracker>()
            )
        );

        return services;
    }
}