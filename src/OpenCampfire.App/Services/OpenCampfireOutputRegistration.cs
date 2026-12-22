using Microsoft.Extensions.DependencyInjection;
using OpenCampfire.Output;
using OpenCampfire.Output.Abstractions;

namespace OpenCampfire.App.Services;

/// <summary>
/// Registers the process-wide output surface for the host. The console and
/// log-file destinations are composed into a single writer, pinned on the
/// static <see cref="AppOutput"/> facade, and exposed through DI as
/// <see cref="IAppOutput"/> so hosts can inject it.
/// </summary>
internal static class OpenCampfireOutputRegistration
{
    internal static IServiceCollection AddOpenCampfireOutput(this IServiceCollection services)
    {
        services.AddSingleton<IAppOutput>(serviceProvider =>
        {
            IOutputWriter writer = new CompositeOutputWriter(
                new ConsoleOutputWriter(),
                new FileOutputWriter());

            // Pin the composed writer on the process-wide facade at
            // registration time, before any hosted service or request can
            // emit output.
            AppOutput.Initialize(writer);
            return new FacadeAppOutput(writer);
        });

        return services;
    }
}