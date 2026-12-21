using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace HRManager.Tests.Integration.Api;

[Trait("Category", "Integration")]
public sealed class HealthEndpointTests
{
    [Fact]
    public async Task LivenessAndReadinessEndpointsUseDatabaseConnectivity()
    {
        var container = new PostgreSqlBuilder("postgres:17-alpine")
            .WithDatabase("hrmanager_tests")
            .Build();

        var cancellationToken = TestContext.Current.CancellationToken;
        await container.StartAsync(cancellationToken);
        try
        {
            await using var factory = new WebApplicationFactory<HRManager.API.ApiEntryPoint>()
                .WithWebHostBuilder(builder =>
                {
                    builder.UseSetting("Database:Provider", "Postgres");
                    builder.UseSetting("ConnectionStrings:DefaultConnection", container.GetConnectionString());
                });
            using var client = factory.CreateClient();

            using var live = await client.GetAsync("/health/live", cancellationToken);
            Assert.Equal(HttpStatusCode.OK, live.StatusCode);

            using var ready = await client.GetAsync("/health/ready", cancellationToken);
            Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
            using var document = JsonDocument.Parse(
                await ready.Content.ReadAsStringAsync(cancellationToken));
            Assert.Equal("Healthy", document.RootElement.GetProperty("status").GetString());
        }
        finally
        {
            await container.DisposeAsync();
        }
    }
}
