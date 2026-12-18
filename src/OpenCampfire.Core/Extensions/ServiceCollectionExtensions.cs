using Microsoft.Extensions.DependencyInjection;
using OpenCampfire.Core.Abstractions.Services;
using OpenCampfire.Core.Abstractions.Stores;
using OpenCampfire.Core.Output.Abstractions;
using Microsoft.Extensions.Configuration;
using OpenCampfire.Core.Abstractions;
using OpenCampfire.Core.Services;
using Discord.Social.CSharp.Sdk;
using OpenCampfire.Core.Options;
using OpenCampfire.Core.Output;
using OpenCampfire.Core.Stores;

namespace OpenCampfire.Core.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddOpenCampfireCore(
        this IServiceCollection services,
        IConfiguration configuration)
    {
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

        services.AddSingleton<ConsoleOutputWriter>();
        services.AddSingleton<FileOutputWriter>();
        services.AddSingleton<IAppOutput>(serviceProvider =>
        {
            // Pin the composed writer (console + log file) on the static
            // facade at registration time, before any hosted service or
            // request can emit output.
            IOutputWriter writer = new CompositeOutputWriter(
                serviceProvider.GetRequiredService<ConsoleOutputWriter>(),
                serviceProvider.GetRequiredService<FileOutputWriter>());
            AppOutput.Initialize(writer);
            return new FacadeAppOutput(writer);
        });

        services.AddSingleton<DiscordClient>();
        services.AddSingleton<IAuthorizationTokenStore, FileAuthorizationTokenStore>();
        services.AddSingleton<IDiscordService, DiscordService>();
        services.AddSingleton<IStreamingService, StreamingService>();
        services.AddSingleton<IOpenCampfire>(serviceProvider => new OpenCampfire(
            serviceProvider.GetRequiredService<IDiscordService>,
            serviceProvider.GetRequiredService<IStreamingService>));

        return services;
    }
}