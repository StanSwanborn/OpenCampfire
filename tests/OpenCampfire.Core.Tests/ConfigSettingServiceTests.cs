using OpenCampfire.Core.Abstractions.Stores;
using OpenCampfire.Core.Settings;
using OpenCampfire.Core.Stores;
using Xunit;

namespace OpenCampfire.Core.Tests;

/// <summary>
/// Covers the dynamic-settings pipeline: compile-time templates drive the
/// settings page, validation is template-based, and edits persist through the
/// config store.
/// </summary>
public sealed class ConfigSettingServiceTests
{
    [Fact]
    public void GetDescriptors_PairsTemplatesWithCurrentValues()
    {
        var store = new FileAppConfigStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        var service = CreateService(store);

        IReadOnlyList<ConfigSettingDescriptor> descriptors = service.GetDescriptors();

        ConfigSettingDescriptor integration = Assert.Single(
            descriptors,
            descriptor => descriptor.Key == "DISCORD:integration");
        Assert.Equal(ConfigSettingType.Bool, integration.Type);
        Assert.Null(integration.Value); // Never written; the page shows "(unset)".

        Assert.Contains(descriptors, descriptor => descriptor.Type == ConfigSettingType.Enum
            && descriptor.Options is { Count: 4 });
    }

    [Fact]
    public void TryUpdate_AcceptsTemplateValidValues_AndPersistsThem()
    {
        string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            var store = new FileAppConfigStore(path);
            var service = CreateService(store);

            Assert.True(service.TryUpdate("DISCORD:integration", "false"));
            Assert.False(store.GetBool("DISCORD:integration", defaultValue: true));

            // The edit is visible through the descriptors too.
            ConfigSettingDescriptor integration = Assert.Single(
                service.GetDescriptors(),
                descriptor => descriptor.Key == "DISCORD:integration");
            Assert.Equal("false", integration.Value);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Theory]
    [InlineData("DISCORD:integration", "maybe")]   // bool template rejects non-bool
    [InlineData("SAMPLE:logLevel", "Trace")]       // enum template rejects unknown option
    [InlineData("UNKNOWN:setting", "value")]       // untemplated key is rejected
    [InlineData("DISCORD:integration", "")]        // empty value is rejected
    public void TryUpdate_RejectsValuesThatFailTheTemplate(string key, string value)
    {
        var service = CreateService(new FileAppConfigStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())));

        Assert.False(service.TryUpdate(key, value));
    }

    [Fact]
    public void TryUpdate_AcceptsEnumValuesFromTheTemplate()
    {
        var service = CreateService(new FileAppConfigStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())));

        Assert.True(service.TryUpdate("SAMPLE:logLevel", "Warning"));
    }

    private static ConfigSettingService CreateService(IAppConfigStore store) =>
        new(store, new OpenCampfireConfigSettingTemplates());
}