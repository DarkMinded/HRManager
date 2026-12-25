using System.Security.Claims;
using Bunit;
using HRManager.Application.Security;
using HRManager.Tests.Support;
using HRManager.WebUI.Components.Layout;
using HRManager.WebUI.Components.Pages;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.Tests.Unit.WebUI;

[Trait("Category", "Unit")]
public class DashboardComponentTests
{
    [Fact]
    public void HomeShowsOnlyCardsAllowedForEachUser()
    {
        using var adminHost = new TestApplicationHost();
        adminHost.AuthorizeAdmin();
        using var adminContext = new BunitContext();
        adminContext.Services.AddSingleton(adminHost.Mediator);
        var adminHome = adminContext.Render<Home>();
        adminHome.WaitForAssertion(() =>
        {
            Assert.Contains("job-offers-card", adminHome.Markup);
            Assert.Contains("timesheets-card", adminHome.Markup);
            Assert.Contains("admin-card", adminHome.Markup);
            Assert.Contains("dashboard-card theme-blue", adminHome.Markup);
            Assert.Contains("dashboard-card theme-green", adminHome.Markup);
            Assert.Contains("dashboard-card theme-purple", adminHome.Markup);
            Assert.Contains("/job-offers", adminHome.Markup);
            Assert.Contains("/timesheets-hub", adminHome.Markup);
            Assert.Contains("/admin", adminHome.Markup);
            Assert.Contains("/account/privacy", adminHome.Markup);
            Assert.Contains("/privacy", adminHome.Markup);
        });

        using var managerHost = new TestApplicationHost();
        managerHost.Authorize(PermissionCatalog.DefaultPermissionsFor(PermissionCatalog.ManagerRole).ToArray());
        using var managerContext = new BunitContext();
        managerContext.Services.AddSingleton(managerHost.Mediator);
        var managerHome = managerContext.Render<Home>();
        managerHome.WaitForAssertion(() =>
        {
            Assert.Contains("job-offers-card", managerHome.Markup);
            Assert.Contains("timesheets-card", managerHome.Markup);
            Assert.DoesNotContain("admin-card", managerHome.Markup);
        });

        using var prospectHost = new TestApplicationHost();
        prospectHost.Authorize(PermissionCatalog.DefaultPermissionsFor(PermissionCatalog.ProspectRole).ToArray());
        using var prospectContext = new BunitContext();
        prospectContext.Services.AddSingleton(prospectHost.Mediator);
        var prospectHome = prospectContext.Render<Home>();
        prospectHome.WaitForAssertion(() =>
        {
            Assert.Contains("job-offers-card", prospectHome.Markup);
            Assert.DoesNotContain("timesheets-card", prospectHome.Markup);
            Assert.DoesNotContain("admin-card", prospectHome.Markup);
        });
    }

    [Fact]
    public void HomeHandlesNoSectionsErrorAndTimesheetsOnly()
    {
        using var limitedHost = new TestApplicationHost();
        limitedHost.Authorize(PermissionCatalog.AccountsRead);
        using var limitedContext = new BunitContext();
        limitedContext.Services.AddSingleton(limitedHost.Mediator);
        var limitedHome = limitedContext.Render<Home>();
        limitedHome.WaitForAssertion(() =>
        {
            Assert.Contains("No sections are available for your account.", limitedHome.Markup);
            Assert.DoesNotContain("job-offers-card", limitedHome.Markup);
            Assert.DoesNotContain("timesheets-card", limitedHome.Markup);
            Assert.DoesNotContain("admin-card", limitedHome.Markup);
        });

        using var timesheetHost = new TestApplicationHost();
        timesheetHost.Authorize(PermissionCatalog.TimesheetsRead);
        using var timesheetContext = new BunitContext();
        timesheetContext.Services.AddSingleton(timesheetHost.Mediator);
        var timesheetHome = timesheetContext.Render<Home>();
        timesheetHome.WaitForAssertion(() =>
        {
            Assert.Contains("timesheets-card", timesheetHome.Markup);
            Assert.DoesNotContain("job-offers-card", timesheetHome.Markup);
            Assert.DoesNotContain("/account/privacy", timesheetHome.Markup);
        });

        using var anonymousHost = new TestApplicationHost();
        using var anonymousContext = new BunitContext();
        anonymousContext.Services.AddSingleton(anonymousHost.Mediator);
        var anonymousHome = anonymousContext.Render<Home>();
        anonymousHome.WaitForAssertion(() => Assert.Contains("Authentication required.", anonymousHome.Markup));
    }

    [Fact]
    public void JobOffersHubShowsCardsByPermission()
    {
        using var adminHost = new TestApplicationHost();
        adminHost.AuthorizeAdmin();
        using var adminContext = new BunitContext();
        adminContext.Services.AddSingleton(adminHost.Mediator);
        var adminHub = adminContext.Render<JobOffersHub>();
        adminHub.WaitForAssertion(() =>
        {
            Assert.Contains("themed-page theme-blue", adminHub.Markup);
            Assert.Contains("positions-card", adminHub.Markup);
            Assert.Contains("new-position-card", adminHub.Markup);
            Assert.Contains("deleted-positions-card", adminHub.Markup);
            Assert.Contains("job-requests-card", adminHub.Markup);
            Assert.Contains("new-job-request-card", adminHub.Markup);
            Assert.Contains("applications-card", adminHub.Markup);
            Assert.Contains("dashboard-card theme-cyan", adminHub.Markup);
            Assert.Contains("dashboard-card theme-teal", adminHub.Markup);
            Assert.Contains("dashboard-card theme-rose", adminHub.Markup);
            Assert.Contains("dashboard-card theme-amber", adminHub.Markup);
            Assert.Contains("dashboard-card theme-orange", adminHub.Markup);
            Assert.Contains("dashboard-card theme-indigo", adminHub.Markup);
            Assert.Contains("/positions/deleted", adminHub.Markup);
            Assert.Contains("/job-requests/new", adminHub.Markup);
            Assert.Contains("Back to dashboard", adminHub.Markup);
        });

        using var managerHost = new TestApplicationHost();
        managerHost.Authorize(PermissionCatalog.DefaultPermissionsFor(PermissionCatalog.ManagerRole).ToArray());
        using var managerContext = new BunitContext();
        managerContext.Services.AddSingleton(managerHost.Mediator);
        var managerHub = managerContext.Render<JobOffersHub>();
        managerHub.WaitForAssertion(() =>
        {
            Assert.Contains("positions-card", managerHub.Markup);
            Assert.Contains("job-requests-card", managerHub.Markup);
            Assert.Contains("new-job-request-card", managerHub.Markup);
            Assert.Contains("applications-card", managerHub.Markup);
            Assert.DoesNotContain("new-position-card", managerHub.Markup);
            Assert.DoesNotContain("deleted-positions-card", managerHub.Markup);
        });

        using var employeeHost = new TestApplicationHost();
        employeeHost.Authorize(PermissionCatalog.PositionsRead);
        using var employeeContext = new BunitContext();
        employeeContext.Services.AddSingleton(employeeHost.Mediator);
        var employeeHub = employeeContext.Render<JobOffersHub>();
        employeeHub.WaitForAssertion(() =>
        {
            Assert.Contains("positions-card", employeeHub.Markup);
            Assert.DoesNotContain("job-requests-card", employeeHub.Markup);
            Assert.DoesNotContain("applications-card", employeeHub.Markup);
        });

        using var emptyHost = new TestApplicationHost();
        emptyHost.Authorize(PermissionCatalog.AccountsRead);
        using var emptyContext = new BunitContext();
        emptyContext.Services.AddSingleton(emptyHost.Mediator);
        var emptyHub = emptyContext.Render<JobOffersHub>();
        emptyHub.WaitForAssertion(() =>
            Assert.Contains("No job offer options are available for your account.", emptyHub.Markup));

        using var anonymousHost = new TestApplicationHost();
        using var anonymousContext = new BunitContext();
        anonymousContext.Services.AddSingleton(anonymousHost.Mediator);
        var forbiddenHub = anonymousContext.Render<JobOffersHub>();
        forbiddenHub.WaitForAssertion(() => Assert.Contains("Authentication required.", forbiddenHub.Markup));
    }

    [Fact]
    public void TimesheetsHubShowsCardsByPermission()
    {
        using var adminHost = new TestApplicationHost();
        adminHost.Authorize(PermissionCatalog.TimesheetsRead, PermissionCatalog.TimesheetsExecute);
        using var adminContext = new BunitContext();
        adminContext.Services.AddSingleton(adminHost.Mediator);
        var adminHub = adminContext.Render<TimesheetsHub>();
        adminHub.WaitForAssertion(() =>
        {
            Assert.Contains("themed-page theme-green", adminHub.Markup);
            Assert.Contains("my-timesheet-card", adminHub.Markup);
            Assert.Contains("review-timesheets-card", adminHub.Markup);
            Assert.Contains("dashboard-card theme-sky", adminHub.Markup);
            Assert.Contains("dashboard-card theme-pink", adminHub.Markup);
            Assert.Contains("/timesheets/review", adminHub.Markup);
        });

        using var employeeHost = new TestApplicationHost();
        employeeHost.Authorize(PermissionCatalog.TimesheetsRead);
        using var employeeContext = new BunitContext();
        employeeContext.Services.AddSingleton(employeeHost.Mediator);
        var employeeHub = employeeContext.Render<TimesheetsHub>();
        employeeHub.WaitForAssertion(() =>
        {
            Assert.Contains("my-timesheet-card", employeeHub.Markup);
            Assert.DoesNotContain("review-timesheets-card", employeeHub.Markup);
        });

        using var reviewerHost = new TestApplicationHost();
        reviewerHost.Authorize(PermissionCatalog.TimesheetsExecute);
        using var reviewerContext = new BunitContext();
        reviewerContext.Services.AddSingleton(reviewerHost.Mediator);
        var reviewerHub = reviewerContext.Render<TimesheetsHub>();
        reviewerHub.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("my-timesheet-card", reviewerHub.Markup);
            Assert.Contains("review-timesheets-card", reviewerHub.Markup);
            Assert.DoesNotContain("No timesheet options", reviewerHub.Markup);
        });

        using var emptyHost = new TestApplicationHost();
        emptyHost.Authorize(PermissionCatalog.AccountsRead);
        using var emptyContext = new BunitContext();
        emptyContext.Services.AddSingleton(emptyHost.Mediator);
        var emptyHub = emptyContext.Render<TimesheetsHub>();
        emptyHub.WaitForAssertion(() =>
            Assert.Contains("No timesheet options are available for your account.", emptyHub.Markup));

        using var anonymousHost = new TestApplicationHost();
        using var anonymousContext = new BunitContext();
        anonymousContext.Services.AddSingleton(anonymousHost.Mediator);
        var forbiddenHub = anonymousContext.Render<TimesheetsHub>();
        forbiddenHub.WaitForAssertion(() => Assert.Contains("Authentication required.", forbiddenHub.Markup));
    }

    [Fact]
    public void AdminHubAllowsOnlyAdminGroup()
    {
        using var adminHost = new TestApplicationHost();
        adminHost.AuthorizeAdmin();
        using var adminContext = new BunitContext();
        adminContext.Services.AddSingleton(adminHost.Mediator);
        var adminHub = adminContext.Render<AdminHub>();
        adminHub.WaitForAssertion(() =>
        {
            Assert.Contains("themed-page theme-purple", adminHub.Markup);
            Assert.Contains("permissions-card", adminHub.Markup);
            Assert.Contains("dashboard-card theme-slate", adminHub.Markup);
            Assert.Contains("/permissions", adminHub.Markup);
            Assert.Contains("Back to dashboard", adminHub.Markup);
        });

        using var managerHost = new TestApplicationHost();
        managerHost.Authorize(PermissionCatalog.RolesRead);
        using var managerContext = new BunitContext();
        managerContext.Services.AddSingleton(managerHost.Mediator);
        var deniedHub = managerContext.Render<AdminHub>();
        deniedHub.WaitForAssertion(() =>
        {
            Assert.Contains("Access denied", deniedHub.Markup);
            Assert.DoesNotContain("permissions-card", deniedHub.Markup);
        });

        using var anonymousHost = new TestApplicationHost();
        using var anonymousContext = new BunitContext();
        anonymousContext.Services.AddSingleton(anonymousHost.Mediator);
        var anonymousHub = anonymousContext.Render<AdminHub>();
        anonymousHub.WaitForAssertion(() =>
            Assert.Contains("Authentication required.", anonymousHub.Markup));
    }

    [Fact]
    public void MainLayoutDisplaysWebUiVersion()
    {
        using var context = new BunitContext();
        context.AddAuthorization();
        context.Services.AddSingleton<AuthenticationStateProvider>(new AnonymousAuthenticationStateProvider());

        var layout = context.Render<CascadingAuthenticationState>(
            parameters => parameters.AddChildContent<MainLayout>());

        Assert.Contains("id=\"webui-version\"", layout.Markup);
        var expectedVersion = typeof(MainLayout).Assembly.GetName().Version?.ToString(3);
        Assert.Contains($"Web UI v{expectedVersion}", layout.Markup);
    }

    private sealed class AnonymousAuthenticationStateProvider : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
    }
}
