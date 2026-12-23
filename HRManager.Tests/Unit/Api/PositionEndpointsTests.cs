using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using HRManager.API;
using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Tests.Support;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HRManager.Tests.Unit.Api;

[Trait("Category", "Unit")]
public class PositionEndpointsTests
{
    [Fact]
    public async Task PositionEndpointsSupportCrudRestoreAndAuthorization()
    {
        using var host = new TestApplicationHost();
        host.Authorize(
            PermissionCatalog.PositionsRead,
            PermissionCatalog.PositionsWrite,
            PermissionCatalog.PositionsExecute);

        await using var factory = CreateFactory(host);
        using var client = factory.CreateClient();

        using var created = await client.PostAsJsonAsync(
            "/api/positions",
            new { name = "Developer", description = "Builds software", hierarchicalLevel = 2 },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var createdId = await created.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);
        Assert.NotEqual(Guid.Empty, createdId);

        using var list = await client.GetAsync("/api/positions", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var listBody = await list.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("Developer", listBody);

        using var get = await client.GetAsync($"/api/positions/{createdId}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        using var updated = await client.PutAsJsonAsync(
            $"/api/positions/{createdId}",
            new { name = "Senior Developer", description = "Reviews software", hierarchicalLevel = 3 },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);

        using var invalid = await client.PostAsJsonAsync(
            "/api/positions",
            new { name = "", description = "", hierarchicalLevel = -1 },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        using var deleted = await client.DeleteAsync($"/api/positions/{createdId}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        using var deletedList = await client.GetAsync("/api/positions/deleted", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, deletedList.StatusCode);
        var deletedBody = await deletedList.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("Senior Developer", deletedBody);

        using var restored = await client.PostAsync($"/api/positions/{createdId}/restore", null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, restored.StatusCode);

        using var missing = await client.GetAsync($"/api/positions/{Guid.NewGuid()}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        host.Authorize();
        using var forbidden = await client.GetAsync("/api/positions", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        host.CurrentUser.UserId = null;
        host.CurrentUser.UserName = null;
        using var unauthorized = await client.GetAsync("/api/positions", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
    }

    private static WebApplicationFactory<ApiEntryPoint> CreateFactory(TestApplicationHost host)
    {
        return new WebApplicationFactory<ApiEntryPoint>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting(
                    "ConnectionStrings:DefaultConnection",
                    "Host=127.0.0.1;Port=5432;Database=hrmanager_tests;Username=hrmanager;Password=unused");
                builder.ConfigureTestServices(services =>
                {
                    services.AddAuthentication(options =>
                        {
                            options.DefaultAuthenticateScheme = "Test";
                            options.DefaultChallengeScheme = "Test";
                            options.DefaultScheme = "Test";
                        })
                        .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
                    services.AddSingleton(host.Mediator);
                    services.AddSingleton<ICurrentUser>(host.CurrentUser);
                    services.AddSingleton<IPermissionService>(host.Permissions);
                });
            });
    }

    private sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly ICurrentUser _currentUser;

        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            ICurrentUser currentUser)
            : base(options, logger, encoder)
        {
            _currentUser = currentUser;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var currentUser = await _currentUser.GetCurrentUserAsync(Context.RequestAborted);
            if (!currentUser.IsAuthenticated)
                return AuthenticateResult.NoResult();

            var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, currentUser.UserId?.ToString() ?? Guid.NewGuid().ToString()),
                    new Claim(ClaimTypes.Name, currentUser.UserName ?? "test-user@example.com")
                ],
                "Test");
            return AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), "Test"));
        }
    }
}
