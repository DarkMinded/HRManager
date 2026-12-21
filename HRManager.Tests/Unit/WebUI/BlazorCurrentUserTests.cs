using System.Security.Claims;
using HRManager.WebUI.Identity;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;

namespace HRManager.Tests.Unit.WebUI;

[Trait("Category", "Unit")]
public class BlazorCurrentUserTests
{
    [Fact]
    public void ReadsUserFromHttpContextWhenAvailable()
    {
        var userId = Guid.NewGuid();
        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                        new Claim(ClaimTypes.Name, "jane@example.com")
                    ],
                    authenticationType: "Test"))
            }
        };

        var currentUser = new BlazorCurrentUser(accessor, new StubAuthenticationStateProvider(new ClaimsPrincipal()));

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal(userId, currentUser.UserId);
        Assert.Equal("jane@example.com", currentUser.UserName);
    }

    [Fact]
    public void FallsBackToAuthenticationStateProviderAndHandlesFailures()
    {
        var userId = Guid.NewGuid();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, "circuit@example.com")
            ],
            authenticationType: "Test"));
        var currentUser = new BlazorCurrentUser(
            new HttpContextAccessor(),
            new StubAuthenticationStateProvider(principal));

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal(userId, currentUser.UserId);
        Assert.Equal("circuit@example.com", currentUser.UserName);

        var failing = new BlazorCurrentUser(
            new HttpContextAccessor(),
            new ThrowingAuthenticationStateProvider());
        Assert.False(failing.IsAuthenticated);
        Assert.Null(failing.UserId);
        Assert.Null(failing.UserName);

        var invalidId = new BlazorCurrentUser(
            new HttpContextAccessor(),
            new StubAuthenticationStateProvider(new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "not-a-guid")],
                authenticationType: "Test"))));
        Assert.Null(invalidId.UserId);
    }

    private sealed class StubAuthenticationStateProvider : AuthenticationStateProvider
    {
        private readonly ClaimsPrincipal _principal;

        public StubAuthenticationStateProvider(ClaimsPrincipal principal)
        {
            _principal = principal;
        }

        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(_principal));
    }

    private sealed class ThrowingAuthenticationStateProvider : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            throw new InvalidOperationException("No circuit.");
    }
}
