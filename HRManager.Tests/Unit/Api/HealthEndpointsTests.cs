using System.Net;
using System.Text.Json;
using HRManager.API;
using HRManager.API.Health;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.Tests.Unit.Api;

[Trait("Category", "Unit")]
public class HealthEndpointsTests
{
    [Fact]
    public async Task LivenessAndReadinessEndpointsReportExpectedStatus()
    {
        var probe = new FakeReadinessProbe();
        await using var factory = CreateFactory(probe);
        using var client = factory.CreateClient();

        using var live = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        await AssertStatusAsync(live, "Healthy");

        using var ready = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        await AssertStatusAsync(ready, "Healthy");

        using var health = await client.GetAsync("/health", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);

        probe.IsReady = false;
        using var unhealthy = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unhealthy.StatusCode);
        await AssertStatusAsync(unhealthy, "Unhealthy");

        using var unhealthyAlias = await client.GetAsync("/health", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unhealthyAlias.StatusCode);
    }

    [Fact]
    public async Task AnonymousApiRequestsReturnUnauthorizedInsteadOfRedirecting()
    {
        var probe = new FakeReadinessProbe();
        await using var factory = CreateFactory(probe);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/positions", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UnknownRouteReturnsProblemDetails()
    {
        var probe = new FakeReadinessProbe();
        await using var factory = CreateFactory(probe);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/missing", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private static WebApplicationFactory<ApiEntryPoint> CreateFactory(FakeReadinessProbe probe) =>
        new WebApplicationFactory<ApiEntryPoint>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting(
                    "ConnectionStrings:DefaultConnection",
                    "Host=127.0.0.1;Port=5432;Database=hrmanager_tests;Username=hrmanager;Password=unused");
                builder.ConfigureTestServices(services =>
                    services.AddSingleton<IDatabaseReadinessProbe>(probe));
            });

    private static async Task AssertStatusAsync(HttpResponseMessage response, string expected)
    {
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(expected, document.RootElement.GetProperty("status").GetString());
    }

    private sealed class FakeReadinessProbe : IDatabaseReadinessProbe
    {
        public bool IsReady { get; set; } = true;

        public Task<bool> IsReadyAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(IsReady);
    }
}
