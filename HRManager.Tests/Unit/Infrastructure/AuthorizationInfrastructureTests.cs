using System.Security.Claims;
using HRManager.Infrastructure.Identity;
using HRManager.Tests.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace HRManager.Tests.Unit.Infrastructure;

[Trait("Category", "Unit")]
public class AuthorizationInfrastructureTests
{
    [Fact]
    public void HttpContextCurrentUserReadsClaims()
    {
        var accessor = new HttpContextAccessor();
        var currentUser = new HttpContextCurrentUser(accessor);

        Assert.False(currentUser.IsAuthenticated);
        Assert.Null(currentUser.UserId);
        Assert.Null(currentUser.UserName);

        var userId = Guid.NewGuid();
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, "jane@example.com")
            ],
            authenticationType: "Test");
        accessor.HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal(userId, currentUser.UserId);
        Assert.Equal("jane@example.com", currentUser.UserName);

        accessor.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "not-a-guid")],
            authenticationType: "Test"));
        Assert.Null(currentUser.UserId);
    }

    [Fact]
    public async Task PermissionAuthorizationHandlerSucceedsOnlyForAuthorizedUsers()
    {
        var currentUser = new FakeCurrentUser();
        var permissions = new FakePermissionService();
        var handler = new PermissionAuthorizationHandler(currentUser, permissions);
        var requirement = new PermissionRequirement("positions.read");

        var anonymousContext = new AuthorizationHandlerContext([requirement], new ClaimsPrincipal(), null);
        await handler.HandleAsync(anonymousContext);
        Assert.False(anonymousContext.HasSucceeded);

        currentUser.UserId = Guid.NewGuid();
        currentUser.UserName = "jane@example.com";
        var deniedContext = new AuthorizationHandlerContext([requirement], new ClaimsPrincipal(), null);
        await handler.HandleAsync(deniedContext);
        Assert.False(deniedContext.HasSucceeded);

        permissions.Grant(currentUser.UserId.Value, "positions.read");
        var grantedContext = new AuthorizationHandlerContext([requirement], new ClaimsPrincipal(), null);
        await handler.HandleAsync(grantedContext);
        Assert.True(grantedContext.HasSucceeded);
    }
}
