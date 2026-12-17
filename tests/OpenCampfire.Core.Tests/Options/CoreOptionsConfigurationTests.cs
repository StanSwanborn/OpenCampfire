using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenCampfire.Core.Extensions;
using OpenCampfire.Core.Options;
using Xunit;

namespace OpenCampfire.Core.Tests.Options;

public sealed class CoreOptionsConfigurationTests
{
    [Fact]
    public void AddOpenCampfireCore_BindsOptionsFromHostConfiguration()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OpenCampfire:Discord:ApplicationId"] = "123456789",
                ["OpenCampfire:NAT:NATServers:Test"] = "stun.example.test:3478",
                ["OpenCampfire:Streaming:WatchBaseUrl"] = "http://localhost:46150"
            })
            .Build();

        ServiceCollection services = new();
        services.AddOpenCampfireCore(configuration);

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.Equal(
            123456789UL,
            provider.GetRequiredService<IOptions<DiscordOptions>>().Value.ApplicationId);
        Assert.Equal(
            "stun.example.test:3478",
            provider.GetRequiredService<IOptions<NATOptions>>().Value.NATServers["Test"]);
        Assert.Equal(
            "http://localhost:46150",
            provider.GetRequiredService<IOptions<StreamingOptions>>().Value.WatchBaseUrl);
    }
}
