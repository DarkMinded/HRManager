using HRManager.Infrastructure.Identity;
using Microsoft.Extensions.Configuration;

namespace HRManager.WebUI.Identity;

public sealed class TestAccountDirectory
{
    public TestAccountDirectory(IConfiguration configuration)
    {
        IsEnabled = configuration.GetValue<bool>("Seed:TestUsers");
        Accounts = IsEnabled ? TestUserCatalog.Accounts : [];
    }

    public bool IsEnabled { get; }

    public IReadOnlyList<TestUserDefinition> Accounts { get; }
}
