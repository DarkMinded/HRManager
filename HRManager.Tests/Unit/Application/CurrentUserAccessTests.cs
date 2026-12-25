using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Tests.Support;

namespace HRManager.Tests.Unit.Application;

[Trait("Category", "Unit")]
public class CurrentUserAccessTests
{
    [Fact]
    public async Task AdminReceivesAdminFlagAndEveryPermission()
    {
        using var host = new TestApplicationHost();
        host.AuthorizeAdmin();

        var result = await host.Mediator.Send(
            new GetCurrentUserAccessQuery(),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.IsAdmin);
        Assert.Equal(
            PermissionCatalog.All.Count,
            result.Value.PermissionKeys.Count);
        Assert.True(result.Value.Has(PermissionCatalog.PositionsWrite));
        Assert.True(result.Value.HasAny(PermissionCatalog.PositionsRead, "unknown"));
        Assert.False(result.Value.Has("unknown.permission"));
        Assert.False(result.Value.HasAny("unknown.one", "unknown.two"));
    }

    [Fact]
    public async Task NonAdminReceivesOnlyGrantedPermissionsAndAnonymousIsRejected()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsRead, PermissionCatalog.TimesheetsRead);

        var result = await host.Mediator.Send(
            new GetCurrentUserAccessQuery(),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.IsAdmin);
        Assert.Equal(
            [PermissionCatalog.PositionsRead, PermissionCatalog.TimesheetsRead],
            result.Value.PermissionKeys);
        Assert.True(result.Value.Has(PermissionCatalog.TimesheetsRead));
        Assert.False(result.Value.Has(PermissionCatalog.RolesWrite));

        host.CurrentUser.UserId = null;
        host.CurrentUser.UserName = null;
        var anonymous = await host.Mediator.Send(
            new GetCurrentUserAccessQuery(),
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(anonymous.Errors).Type);
        Assert.Equal("Authentication required.", anonymous.Errors[0].Message);

        host.CurrentUser.IsAuthenticatedOverride = true;
        var missingId = await host.Mediator.Send(
            new GetCurrentUserAccessQuery(),
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(missingId.Errors).Type);
    }
}
