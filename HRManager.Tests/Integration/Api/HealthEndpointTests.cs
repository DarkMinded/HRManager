using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HRManager.Tests.Integration.Api;

[Trait("Category", "Integration")]
public sealed class HealthEndpointTests : IClassFixture<WebApplicationFactory<HRManager.API.ApiEntryPoint>>
{
    private readonly WebApplicationFactory<HRManager.API.ApiEntryPoint> _factory;

    public HealthEndpointTests(WebApplicationFactory<HRManager.API.ApiEntryPoint> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetHealthReturnsHealthyStatus()
    {
        using var client = _factory
            .WithWebHostBuilder(builder => builder.UseSetting(
                "ConnectionStrings:DefaultConnection",
                "Host=127.0.0.1;Port=5432;Database=hrmanager_tests;Username=hrmanager;Password=unused"))
            .CreateClient();

        using var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("Healthy", document.RootElement.GetProperty("status").GetString());
    }
}
