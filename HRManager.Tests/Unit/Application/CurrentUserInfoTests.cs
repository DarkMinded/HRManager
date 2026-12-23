using System.Security.Claims;
using HRManager.Application.Common;

namespace HRManager.Tests.Unit.Application;

[Trait("Category", "Unit")]
public class CurrentUserInfoTests
{
    [Fact]
    public void FromPrincipalMapsNullAndPrincipalWithoutIdentityToAnonymous()
    {
        Assert.Equal(CurrentUserInfo.Anonymous, CurrentUserInfo.FromPrincipal(null));

        var withoutIdentity = CurrentUserInfo.FromPrincipal(new ClaimsPrincipal());
        Assert.False(withoutIdentity.IsAuthenticated);
        Assert.Null(withoutIdentity.UserId);
        Assert.Null(withoutIdentity.UserName);
    }

    [Fact]
    public void FromPrincipalReadsClaimsAndAuthenticationState()
    {
        var userId = Guid.NewGuid();
        var authenticated = CurrentUserInfo.FromPrincipal(new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, "jane@example.com")
            ],
            authenticationType: "Test")));
        Assert.True(authenticated.IsAuthenticated);
        Assert.Equal(userId, authenticated.UserId);
        Assert.Equal("jane@example.com", authenticated.UserName);

        var unauthenticated = CurrentUserInfo.FromPrincipal(new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "not-a-guid"),
                new Claim(ClaimTypes.Name, "guest")
            ])));
        Assert.False(unauthenticated.IsAuthenticated);
        Assert.Null(unauthenticated.UserId);
        Assert.Equal("guest", unauthenticated.UserName);

        var unauthenticatedWithId = CurrentUserInfo.FromPrincipal(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())])));
        Assert.False(unauthenticatedWithId.IsAuthenticated);
        Assert.Equal(userId, unauthenticatedWithId.UserId);
    }
}
