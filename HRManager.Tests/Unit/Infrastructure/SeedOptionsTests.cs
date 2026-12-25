using HRManager.Infrastructure.Identity;
using Microsoft.Extensions.Configuration;

namespace HRManager.Tests.Unit.Infrastructure;

[Trait("Category", "Unit")]
public class SeedOptionsTests
{
    [Fact]
    public void ConfigurationWithoutSeedSettingsUsesDefaultAdminAccount()
    {
        var options = SeedOptions.FromConfiguration(new ConfigurationBuilder().Build());

        Assert.Equal("admin@hrmanager.local", SeedOptions.DefaultAdminEmail);
        Assert.Equal("Admin123!", SeedOptions.DefaultAdminPassword);
        Assert.Equal("Administrator", SeedOptions.DefaultAdminDisplayName);
        Assert.Equal(SeedOptions.DefaultAdminEmail, options.AdminEmail);
        Assert.Equal(SeedOptions.DefaultAdminPassword, options.AdminPassword);
        Assert.Equal(SeedOptions.DefaultAdminDisplayName, options.AdminDisplayName);
    }

    [Fact]
    public void ConfigurationOverridesAndTrimsAdminAccountSettings()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seed:AdminEmail"] = " root@example.com ",
                ["Seed:AdminPassword"] = "Secret123!",
                ["Seed:AdminDisplayName"] = " Root Admin "
            })
            .Build();

        var configured = SeedOptions.FromConfiguration(configuration);
        Assert.Equal("root@example.com", configured.AdminEmail);
        Assert.Equal("Secret123!", configured.AdminPassword);
        Assert.Equal("Root Admin", configured.AdminDisplayName);

        var blankConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seed:AdminEmail"] = " ",
                ["Seed:AdminPassword"] = "",
                ["Seed:AdminDisplayName"] = "\t"
            })
            .Build();
        var defaults = SeedOptions.FromConfiguration(blankConfiguration);
        Assert.Equal(SeedOptions.DefaultAdminEmail, defaults.AdminEmail);
        Assert.Equal(SeedOptions.DefaultAdminPassword, defaults.AdminPassword);
        Assert.Equal(SeedOptions.DefaultAdminDisplayName, defaults.AdminDisplayName);
    }

    [Fact]
    public void ConfigurationReadsTestUserSeedFlag()
    {
        var disabled = SeedOptions.FromConfiguration(new ConfigurationBuilder().Build());
        Assert.False(disabled.IncludeTestUsers);

        var enabledConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seed:TestUsers"] = "true"
            })
            .Build();
        var enabled = SeedOptions.FromConfiguration(enabledConfiguration);
        Assert.True(enabled.IncludeTestUsers);
    }
}
