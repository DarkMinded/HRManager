using Bunit;
using HRManager.Application.Auth;
using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Tests.Support;
using HRManager.WebUI.Components.Pages;
using HRManager.WebUI.Identity;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.Tests.Unit.WebUI;

[Trait("Category", "Unit")]
public class AccountPrivacyComponentTests
{
    [Fact]
    public void ExportRendersPersonalDataAndEraseSignsOut()
    {
        using var host = new TestApplicationHost();
        var userId = host.Authorize(PermissionCatalog.AccountsRead, PermissionCatalog.AccountsExecute);
        var account = host.Accounts.AddAccount(
            "jane@example.com",
            "Password1!",
            "Jane",
            userId: userId);
        account.Roles.Add(PermissionCatalog.EmployeeRole);
        host.Accounts.Consents.Add(new StoredConsent(
            userId,
            Guid.NewGuid(),
            ConsentTypeCatalog.PrivacyNotice,
            PrivacyNoticeCatalog.CurrentVersion,
            TestApplicationHost.UtcNow.UtcDateTime));
        host.Accounts.ExternalIdentities.Add(new StoredExternalIdentity(
            userId,
            Guid.NewGuid(),
            IdentityProviderCatalog.Google,
            "google-subject"));
        host.Accounts.TimesheetExports.Add(new TimesheetExport(
            new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc),
            "Draft",
            8m,
            [new TimesheetEntryExport(new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc), 8m, "Development")]));

        var authentication = new FakePortalAuthentication();
        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);
        context.Services.AddSingleton<IPortalAuthentication>(authentication);
        var navigation = context.Services.GetRequiredService<NavigationManager>();

        var cut = context.Render<AccountPrivacy>();
        cut.Find("#export-account").Click();
        cut.WaitForAssertion(() =>
        {
            var export = cut.Find("#account-export").TextContent;
            Assert.Contains("jane@example.com", export);
            Assert.Contains(PermissionCatalog.EmployeeRole, export);
            Assert.Contains(IdentityProviderCatalog.Google, export);
            Assert.Contains("Development", export);
        });

        cut.Find("#erase-account").Click();
        cut.WaitForAssertion(() => Assert.True(authentication.SignedOut));
        Assert.EndsWith("/", navigation.Uri);
        Assert.Empty(host.Accounts.Accounts);
        Assert.Equal(userId, Assert.Single(host.Accounts.DeletedAccountIds));
    }

    [Fact]
    public void UnauthorizedOperationsShowPermissionErrors()
    {
        using var host = new TestApplicationHost();
        var userId = host.Authorize();
        host.Accounts.AddAccount("jane@example.com", "Password1!", userId: userId);

        var authentication = new FakePortalAuthentication();
        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);
        context.Services.AddSingleton<IPortalAuthentication>(authentication);

        var cut = context.Render<AccountPrivacy>();
        cut.Find("#export-account").Click();
        cut.WaitForAssertion(() => Assert.Contains(
            $"Permission '{PermissionCatalog.AccountsRead}' is required.",
            cut.Markup));

        cut.Find("#erase-account").Click();
        cut.WaitForAssertion(() => Assert.Contains(
            $"Permission '{PermissionCatalog.AccountsExecute}' is required.",
            cut.Markup));
        Assert.Single(host.Accounts.Accounts);
    }

    [Fact]
    public void MissingAccountShowsNotFoundError()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.AccountsRead, PermissionCatalog.AccountsExecute);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);
        context.Services.AddSingleton<IPortalAuthentication>(new FakePortalAuthentication());

        var cut = context.Render<AccountPrivacy>();
        cut.Find("#export-account").Click();
        cut.WaitForAssertion(() => Assert.Contains("Account not found.", cut.Markup));

        cut.Find("#erase-account").Click();
        cut.WaitForAssertion(() => Assert.Contains("Account not found.", cut.Markup));
    }

    private sealed class FakePortalAuthentication : IPortalAuthentication
    {
        public bool SignedOut { get; private set; }

        public Task<Result> SignInAsync(string email, string password) =>
            Task.FromResult(Result.Success());

        public Task<bool> SignInByUserIdAsync(Guid userId) => Task.FromResult(true);

        public Task SignOutAsync()
        {
            SignedOut = true;
            return Task.CompletedTask;
        }
    }
}
