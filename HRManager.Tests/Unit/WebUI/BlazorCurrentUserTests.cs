using System.Security.Claims;
using HRManager.WebUI.Identity;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;

namespace HRManager.Tests.Unit.WebUI;

[Trait("Category", "Unit")]
public class BlazorCurrentUserTests
{
    [Fact]
    public async Task ReadsUserFromHttpContextWhenAvailable()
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
        var user = await currentUser.GetCurrentUserAsync(TestContext.Current.CancellationToken);

        Assert.True(user.IsAuthenticated);
        Assert.Equal(userId, user.UserId);
        Assert.Equal("jane@example.com", user.UserName);
    }

    [Fact]
    public async Task FallsBackToAuthenticationStateProviderAndHandlesFailures()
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

        var user = await currentUser.GetCurrentUserAsync(TestContext.Current.CancellationToken);
        Assert.True(user.IsAuthenticated);
        Assert.Equal(userId, user.UserId);
        Assert.Equal("circuit@example.com", user.UserName);

        var failing = new BlazorCurrentUser(
            new HttpContextAccessor(),
            new ThrowingAuthenticationStateProvider());
        var anonymous = await failing.GetCurrentUserAsync(TestContext.Current.CancellationToken);
        Assert.False(anonymous.IsAuthenticated);
        Assert.Null(anonymous.UserId);
        Assert.Null(anonymous.UserName);

        var invalidId = new BlazorCurrentUser(
            new HttpContextAccessor(),
            new StubAuthenticationStateProvider(new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "not-a-guid")],
                authenticationType: "Test"))));
        Assert.Null((await invalidId.GetCurrentUserAsync(TestContext.Current.CancellationToken)).UserId);
    }

    [Fact]
    public async Task DoesNotBlockWhileAuthenticationStateIsPending()
    {
        var completion = new TaskCompletionSource<AuthenticationState>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var currentUser = new BlazorCurrentUser(
            new HttpContextAccessor(),
            new DeferredAuthenticationStateProvider(completion.Task));

        var pending = currentUser.GetCurrentUserAsync(TestContext.Current.CancellationToken);
        Assert.False(pending.IsCompleted);

        var userId = Guid.NewGuid();
        completion.SetResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, "deferred@example.com")
            ],
            authenticationType: "Test"))));

        var user = await pending;
        Assert.True(user.IsAuthenticated);
        Assert.Equal(userId, user.UserId);
        Assert.Equal("deferred@example.com", user.UserName);
    }

    [Fact]
    public async Task HonorCancellationWhileWaitingForAuthenticationState()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var currentUser = new BlazorCurrentUser(
            new HttpContextAccessor(),
            new DeferredAuthenticationStateProvider(
                new TaskCompletionSource<AuthenticationState>().Task));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => currentUser.GetCurrentUserAsync(cancellation.Token));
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

    private sealed class DeferredAuthenticationStateProvider : AuthenticationStateProvider
    {
        private readonly Task<AuthenticationState> _task;

        public DeferredAuthenticationStateProvider(Task<AuthenticationState> task)
        {
            _task = task;
        }

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => _task;
    }
}
