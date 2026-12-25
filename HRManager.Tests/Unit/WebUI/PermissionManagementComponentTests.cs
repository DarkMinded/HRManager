using Bunit;
using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Tests.Support;
using HRManager.WebUI.Components.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.Tests.Unit.WebUI;

[Trait("Category", "Unit")]
public class PermissionManagementComponentTests
{
    [Fact]
    public void AdminCanViewEditGroupPermissionsAndAssignUserGroups()
    {
        using var host = new TestApplicationHost();
        var adminUserId = host.AuthorizeAdmin();
        host.PermissionGroups.AddUser(
            "admin@example.com",
            "Administrator",
            adminUserId,
            PermissionCatalog.AdminRole);
        var employee = host.PermissionGroups.AddUser(
            "employee@example.com",
            "Employee",
            groupNames: PermissionCatalog.EmployeeRole);
        var employeeGroupId = host.PermissionGroups.GroupId(PermissionCatalog.EmployeeRole);
        var managerGroupId = host.PermissionGroups.GroupId(PermissionCatalog.ManagerRole);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<PermissionManagement>();
        cut.WaitForAssertion(() =>
        {
            Assert.Contains("themed-page theme-slate", cut.Markup);
            Assert.Contains("Permission management", cut.Markup);
            Assert.Contains("Groups are permission templates", cut.Markup);
            Assert.Contains("admin@example.com", cut.Markup);
            Assert.Contains("employee@example.com", cut.Markup);
            Assert.Contains("Administrators always have every permission.", cut.Markup);
        });

        Assert.DoesNotContain(
            $"save-group-{PermissionCatalog.AdminRole}",
            cut.Markup);

        cut.Find($"[id='group-{PermissionCatalog.EmployeeRole}-{PermissionCatalog.PositionsRead}']")
            .Change(false);
        cut.Find($"[id='group-{PermissionCatalog.EmployeeRole}-{PermissionCatalog.PositionsWrite}']")
            .Change(true);
        cut.Find($"#save-group-{PermissionCatalog.EmployeeRole}").Click();
        cut.WaitForAssertion(() => Assert.Contains("Group permissions updated.", cut.Markup));

        var updatedGroup = Assert.Single(
            host.PermissionGroups.Groups,
            group => group.GroupId == employeeGroupId);
        Assert.DoesNotContain(PermissionCatalog.PositionsRead, updatedGroup.PermissionKeys);
        Assert.Contains(PermissionCatalog.PositionsWrite, updatedGroup.PermissionKeys);

        cut.Find($"#user-{employee.UserId}-{PermissionCatalog.ManagerRole}").Change(true);
        cut.Find($"#save-user-{employee.UserId}").Click();
        cut.WaitForAssertion(() => Assert.Contains("User groups updated.", cut.Markup));

        var updatedUser = Assert.Single(
            host.PermissionGroups.Users,
            user => user.UserId == employee.UserId);
        Assert.Contains(employeeGroupId, updatedUser.GroupIds);
        Assert.Contains(managerGroupId, updatedUser.GroupIds);
    }

    [Fact]
    public void NonAdminSeesDeniedMessageInsteadOfPermissionManagement()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.RolesRead, PermissionCatalog.RolesWrite);
        host.PermissionGroups.AddUser("admin@example.com", groupNames: PermissionCatalog.AdminRole);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<PermissionManagement>();
        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Administrators group is required.", cut.Markup);
            Assert.DoesNotContain("Groups are permission templates", cut.Markup);
        });
    }

    [Fact]
    public void SaveFailureShowsErrorAndKeepsState()
    {
        using var host = new TestApplicationHost();
        var adminUserId = host.AuthorizeAdmin();
        host.PermissionGroups.AddUser(
            "admin@example.com",
            "Administrator",
            adminUserId,
            PermissionCatalog.AdminRole);
        var adminGroupId = host.PermissionGroups.GroupId(PermissionCatalog.AdminRole);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<PermissionManagement>();
        cut.WaitForAssertion(() => Assert.Contains("admin@example.com", cut.Markup));

        cut.Find($"#user-{adminUserId}-{PermissionCatalog.AdminRole}").Change(false);
        cut.Find($"#save-user-{adminUserId}").Click();
        cut.WaitForAssertion(() =>
            Assert.Contains("At least one administrator is required.", cut.Markup));

        var user = Assert.Single(
            host.PermissionGroups.Users,
            item => item.UserId == adminUserId);
        Assert.Contains(adminGroupId, user.GroupIds);
    }

    [Fact]
    public void GroupSaveFailureShowsErrorAndKeepsPermissions()
    {
        using var host = new TestApplicationHost();
        var adminUserId = host.AuthorizeAdmin();
        host.PermissionGroups.AddUser(
            "admin@example.com",
            "Administrator",
            adminUserId,
            PermissionCatalog.AdminRole);
        var employeeGroupId = host.PermissionGroups.GroupId(PermissionCatalog.EmployeeRole);
        host.PermissionGroups.NextGroupUpdateResult = Result.Failure(
            new ResultError(ResultErrorType.Failure, "Storage failed."));

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<PermissionManagement>();
        cut.WaitForAssertion(() => Assert.Contains("admin@example.com", cut.Markup));

        cut.Find($"[id='group-{PermissionCatalog.EmployeeRole}-{PermissionCatalog.PositionsRead}']")
            .Change(false);
        cut.Find($"#save-group-{PermissionCatalog.EmployeeRole}").Click();
        cut.WaitForAssertion(() =>
            Assert.Contains("Storage failed.", cut.Markup));

        var group = Assert.Single(
            host.PermissionGroups.Groups,
            item => item.GroupId == employeeGroupId);
        Assert.Contains(PermissionCatalog.PositionsRead, group.PermissionKeys);
    }
}
