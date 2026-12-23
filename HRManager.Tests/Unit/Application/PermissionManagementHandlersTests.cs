using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Tests.Support;

namespace HRManager.Tests.Unit.Application;

[Trait("Category", "Unit")]
public class PermissionManagementHandlersTests
{
    [Fact]
    public async Task AdminCanQueryGroupsPermissionsAndUsers()
    {
        using var host = new TestApplicationHost();
        var adminUserId = host.AuthorizeAdmin();
        host.PermissionGroups.AddUser(
            "admin@example.com",
            "Administrator",
            adminUserId,
            PermissionCatalog.AdminRole);
        host.PermissionGroups.AddUser(
            "employee@example.com",
            groupNames: PermissionCatalog.EmployeeRole);

        var result = await host.Mediator.Send(
            new GetPermissionManagementQuery(),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(PermissionCatalog.Roles.Count, result.Value!.Groups.Count);
        Assert.Equal(PermissionCatalog.All.Count, result.Value.Permissions.Count);
        Assert.Equal(2, result.Value.Users.Count);

        var employeeGroup = Assert.Single(
            result.Value.Groups,
            group => group.Name == PermissionCatalog.EmployeeRole);
        Assert.Contains(PermissionCatalog.PositionsRead, employeeGroup.PermissionKeys);

        var permission = Assert.Single(
            result.Value.Permissions,
            item => item.Key == PermissionCatalog.PositionsRead);
        Assert.NotEqual(Guid.Empty, permission.PermissionId);
        Assert.Equal("positions", permission.Resource);
        Assert.Equal(PermissionCatalog.ReadAction, permission.Action);
        Assert.Equal("View positions", permission.Description);

        var adminUser = Assert.Single(
            result.Value.Users,
            user => user.UserId == adminUserId);
        Assert.Equal("admin@example.com", adminUser.Email);
        Assert.Equal("Administrator", adminUser.DisplayName);
        Assert.Contains(host.PermissionGroups.GroupId(PermissionCatalog.AdminRole), adminUser.GroupIds);

        var audit = Assert.Single(host.Audit.Entries);
        Assert.Equal("permissions.query", audit.Action);
        Assert.Equal("PermissionGroup", audit.EntityType);
        Assert.Equal(AuditOutcomeCatalog.Success, audit.Outcome);
    }

    [Fact]
    public async Task PermissionManagementQueryRequiresAdminGroup()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.RolesRead, PermissionCatalog.RolesWrite);

        var forbidden = await host.Mediator.Send(
            new GetPermissionManagementQuery(),
            TestContext.Current.CancellationToken);

        Assert.True(forbidden.IsForbidden);
        Assert.Equal("Administrators group is required.", Assert.Single(forbidden.Errors).Message);
        Assert.Equal(0, host.PermissionGroups.SnapshotCalls);
        var denied = Assert.Single(host.Audit.Entries);
        Assert.Equal("authorization.denied", denied.Action);
        Assert.Equal(AuditOutcomeCatalog.Denied, denied.Outcome);
        Assert.Equal("Administrators group is required.", denied.Details);
        Assert.Equal("test-user@example.com", denied.UserName);

        host.CurrentUser.UserId = null;
        host.CurrentUser.UserName = null;
        var anonymous = await host.Mediator.Send(
            new GetPermissionManagementQuery(),
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(anonymous.Errors).Type);
        Assert.Equal("Authentication required.", anonymous.Errors[0].Message);
    }

    [Fact]
    public async Task UpdateGroupPermissionsReplacesTemplateNormalizesAndAudits()
    {
        using var host = new TestApplicationHost();
        host.AuthorizeAdmin();
        var employeeGroupId = host.PermissionGroups.GroupId(PermissionCatalog.EmployeeRole);

        var result = await host.Mediator.Send(
            new UpdateGroupPermissionsCommand
            {
                GroupId = employeeGroupId,
                PermissionKeys =
                [
                    PermissionCatalog.PositionsWrite,
                    " " + PermissionCatalog.TimesheetsRead + " ",
                    PermissionCatalog.PositionsWrite
                ]
            },
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, host.PermissionGroups.GroupUpdateCalls);
        var updated = Assert.Single(
            host.PermissionGroups.Groups,
            group => group.GroupId == employeeGroupId);
        Assert.Equal(
            [PermissionCatalog.PositionsWrite, PermissionCatalog.TimesheetsRead],
            updated.PermissionKeys);

        var audit = Assert.Single(host.Audit.Entries);
        Assert.Equal("permissions.group.update", audit.Action);
        Assert.Equal("PermissionGroup", audit.EntityType);
        Assert.Equal(AuditOutcomeCatalog.Success, audit.Outcome);
    }

    [Fact]
    public async Task UpdateGroupPermissionsValidatesInputAndProtectsAdminGroup()
    {
        using var host = new TestApplicationHost();
        host.AuthorizeAdmin();
        var employeeGroupId = host.PermissionGroups.GroupId(PermissionCatalog.EmployeeRole);
        var adminGroupId = host.PermissionGroups.GroupId(PermissionCatalog.AdminRole);

        var invalid = await host.Mediator.Send(
            new UpdateGroupPermissionsCommand
            {
                GroupId = Guid.Empty,
                PermissionKeys = [" "]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(
            ["Group identifier is required.", "Permission key is required."],
            invalid.Errors.Select(error => error.Message));
        Assert.All(invalid.Errors, error => Assert.Equal(ResultErrorType.Validation, error.Type));

        var missingGroup = await host.Mediator.Send(
            new UpdateGroupPermissionsCommand
            {
                GroupId = Guid.NewGuid(),
                PermissionKeys = [PermissionCatalog.PositionsRead]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingGroup.Errors).Type);
        Assert.Equal("Group not found.", missingGroup.Errors[0].Message);

        var unknownPermission = await host.Mediator.Send(
            new UpdateGroupPermissionsCommand
            {
                GroupId = employeeGroupId,
                PermissionKeys = ["unknown.permission"]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(unknownPermission.Errors).Type);
        Assert.Equal(
            "Permission 'unknown.permission' was not found.",
            unknownPermission.Errors[0].Message);

        var immutableAdmin = await host.Mediator.Send(
            new UpdateGroupPermissionsCommand
            {
                GroupId = adminGroupId,
                PermissionKeys = [PermissionCatalog.PositionsRead]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(immutableAdmin.Errors).Type);
        Assert.Equal(
            "Administrators group always has all permissions.",
            immutableAdmin.Errors[0].Message);
        Assert.Equal(0, host.PermissionGroups.GroupUpdateCalls);

        host.PermissionGroups.NextGroupUpdateResult = Result.Failure(
            new ResultError(ResultErrorType.Failure, "Storage failed."));
        var storageFailure = await host.Mediator.Send(
            new UpdateGroupPermissionsCommand
            {
                GroupId = employeeGroupId,
                PermissionKeys = [PermissionCatalog.PositionsRead]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal("Storage failed.", Assert.Single(storageFailure.Errors).Message);
    }

    [Fact]
    public async Task UpdateUserGroupsAssignsGroupsAndAudits()
    {
        using var host = new TestApplicationHost();
        host.AuthorizeAdmin();
        var user = host.PermissionGroups.AddUser(
            "employee@example.com",
            groupNames: PermissionCatalog.EmployeeRole);
        var employeeGroupId = host.PermissionGroups.GroupId(PermissionCatalog.EmployeeRole);
        var managerGroupId = host.PermissionGroups.GroupId(PermissionCatalog.ManagerRole);

        var result = await host.Mediator.Send(
            new UpdateUserGroupsCommand
            {
                UserId = user.UserId,
                GroupIds = [employeeGroupId, managerGroupId, managerGroupId]
            },
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, host.PermissionGroups.UserGroupUpdateCalls);
        var updated = Assert.Single(
            host.PermissionGroups.Users,
            item => item.UserId == user.UserId);
        Assert.Equal([employeeGroupId, managerGroupId], updated.GroupIds);
        var audit = Assert.Single(host.Audit.Entries);
        Assert.Equal("permissions.user-groups.update", audit.Action);
        Assert.Equal("Account", audit.EntityType);
        Assert.Equal(AuditOutcomeCatalog.Success, audit.Outcome);
    }

    [Fact]
    public async Task UpdateUserGroupsValidatesAndKeepsAtLeastOneAdministrator()
    {
        using var host = new TestApplicationHost();
        var adminUserId = host.AuthorizeAdmin();
        var admin = host.PermissionGroups.AddUser(
            "admin@example.com",
            "Administrator",
            adminUserId,
            PermissionCatalog.AdminRole);
        var other = host.PermissionGroups.AddUser(
            "employee@example.com",
            groupNames: PermissionCatalog.EmployeeRole);
        var adminGroupId = host.PermissionGroups.GroupId(PermissionCatalog.AdminRole);
        var employeeGroupId = host.PermissionGroups.GroupId(PermissionCatalog.EmployeeRole);

        var invalid = await host.Mediator.Send(
            new UpdateUserGroupsCommand
            {
                UserId = Guid.Empty,
                GroupIds = [Guid.Empty]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(
            ["Account identifier is required.", "Group identifier is required."],
            invalid.Errors.Select(error => error.Message));

        var missingUser = await host.Mediator.Send(
            new UpdateUserGroupsCommand
            {
                UserId = Guid.NewGuid(),
                GroupIds = [employeeGroupId]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingUser.Errors).Type);
        Assert.Equal("Account not found.", missingUser.Errors[0].Message);

        var unknownGroupId = Guid.NewGuid();
        var unknownGroup = await host.Mediator.Send(
            new UpdateUserGroupsCommand
            {
                UserId = other.UserId,
                GroupIds = [unknownGroupId]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(unknownGroup.Errors).Type);
        Assert.Equal($"Group '{unknownGroupId}' was not found.", unknownGroup.Errors[0].Message);

        var lastAdmin = await host.Mediator.Send(
            new UpdateUserGroupsCommand
            {
                UserId = admin.UserId,
                GroupIds = [employeeGroupId]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(lastAdmin.Errors).Type);
        Assert.Equal("At least one administrator is required.", lastAdmin.Errors[0].Message);
        Assert.Equal(0, host.PermissionGroups.UserGroupUpdateCalls);

        var promote = await host.Mediator.Send(
            new UpdateUserGroupsCommand
            {
                UserId = other.UserId,
                GroupIds = [employeeGroupId, adminGroupId]
            },
            TestContext.Current.CancellationToken);
        Assert.True(promote.IsSuccess);

        var demoteEmployee = await host.Mediator.Send(
            new UpdateUserGroupsCommand
            {
                UserId = other.UserId,
                GroupIds = [employeeGroupId]
            },
            TestContext.Current.CancellationToken);
        Assert.True(demoteEmployee.IsSuccess);

        var removeAdmin = await host.Mediator.Send(
            new UpdateUserGroupsCommand
            {
                UserId = admin.UserId,
                GroupIds = []
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(removeAdmin.Errors).Type);

        host.PermissionGroups.NextUserGroupUpdateResult = Result.Failure(
            new ResultError(ResultErrorType.Failure, "Storage failed."));
        var storageFailure = await host.Mediator.Send(
            new UpdateUserGroupsCommand
            {
                UserId = other.UserId,
                GroupIds = [employeeGroupId]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal("Storage failed.", Assert.Single(storageFailure.Errors).Message);
    }

    [Fact]
    public async Task UpdateUserGroupsThrowsWhenAdminGroupIsNotSeeded()
    {
        using var host = new TestApplicationHost();
        host.AuthorizeAdmin();
        var user = host.PermissionGroups.AddUser(
            "employee@example.com",
            groupNames: PermissionCatalog.EmployeeRole);
        host.PermissionGroups.Groups.RemoveAll(group => group.Name == PermissionCatalog.AdminRole);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => host.Mediator.Send(
                new UpdateUserGroupsCommand
                {
                    UserId = user.UserId,
                    GroupIds = [host.PermissionGroups.GroupId(PermissionCatalog.EmployeeRole)]
                },
                TestContext.Current.CancellationToken));
        Assert.Equal("Administrators group is not seeded.", exception.Message);
    }

    [Fact]
    public async Task AuthenticatedUserWithoutIdentifierIsUnauthorized()
    {
        using var host = new TestApplicationHost();
        host.AuthorizeAdmin();
        host.CurrentUser.IsAuthenticatedOverride = true;
        host.CurrentUser.UserId = null;

        var result = await host.Mediator.Send(
            new GetPermissionManagementQuery(),
            TestContext.Current.CancellationToken);

        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(result.Errors).Type);
        Assert.Equal("Authentication required.", result.Errors[0].Message);
    }
}
