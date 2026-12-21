using HRManager.Infrastructure;
using HRManager.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.Tests.Unit.Infrastructure;

[Trait("Category", "Unit")]
public class DependencyInjectionTests
{
    private const string PostgresConnectionString =
        "Host=localhost;Database=hrmanager;Username=hrmanager;Password=unused";

    private const string SqlServerConnectionString =
        "Server=localhost;Database=hrmanager;User Id=sa;Password=unused;TrustServerCertificate=True";

    [Fact]
    public void AddInfrastructureDefaultsToPostgres()
    {
        using var provider = BuildServiceProvider(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = PostgresConnectionString
        });

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", context.Database.ProviderName);
    }

    [Fact]
    public void AddInfrastructureSelectsSqlServerWhenConfigured()
    {
        using var provider = BuildServiceProvider(new Dictionary<string, string?>
        {
            ["Database:Provider"] = "SqlServer",
            ["ConnectionStrings:DefaultConnection"] = SqlServerConnectionString
        });

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", context.Database.ProviderName);
    }

    [Fact]
    public void AddInfrastructureRejectsUnknownProvider()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Database:Provider"] = "Oracle",
            ["ConnectionStrings:DefaultConnection"] = PostgresConnectionString
        });

        var exception = Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddInfrastructure(configuration));
        Assert.Contains("Oracle", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddInfrastructureRequiresConnectionString()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Database:Provider"] = "Postgres"
        });

        var exception = Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddInfrastructure(configuration));
        Assert.Contains("DefaultConnection", exception.Message, StringComparison.Ordinal);
    }

    private static ServiceProvider BuildServiceProvider(Dictionary<string, string?> values)
    {
        var services = new ServiceCollection();
        services.AddInfrastructure(BuildConfiguration(values));
        return services.BuildServiceProvider();
    }

    private static IConfiguration BuildConfiguration(Dictionary<string, string?> values)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }
}
