using System.Globalization;
using Bunit;
using HRManager.Application.Common;
using HRManager.Application.Positions;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Tests.Support;
using HRManager.WebUI.Components;
using HRManager.WebUI.Components.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.Tests.Unit.WebUI;

[Trait("Category", "Unit")]
public class WebUIComponentTests
{
    [Fact]
    public void AccessDeniedAndHomeRenderExpectedContent()
    {
        using var context = new BunitContext();

        var denied = context.Render<AccessDenied>();
        Assert.Contains("Access denied", denied.Markup);
        Assert.Contains("do not have permission", denied.Markup);

        var home = context.Render<Home>();
        Assert.Contains("HRManager portal", home.Markup);
        Assert.Contains("/positions", home.Markup);
    }

    [Fact]
    public void PositionsListShowsPositionsAndBlocksUnauthorizedDelete()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsRead);
        host.Positions.Items.Add(new Position("Developer", "Builds software", 2));

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<PositionsList>();

        cut.WaitForAssertion(() => Assert.Contains("Developer", cut.Markup));
        Assert.Contains("Builds software", cut.Markup);
        Assert.Contains("Page 1 of 1", cut.Markup);

        cut.Find("button.btn-outline-danger").Click();
        cut.WaitForAssertion(() => Assert.Contains($"Permission '{PermissionCatalog.PositionsExecute}' is required.", cut.Markup));
        Assert.Contains("Developer", cut.Markup);
    }

    [Fact]
    public void PositionsListDeletesWhenAuthorizedAndHandlesSearch()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsRead, PermissionCatalog.PositionsExecute);
        var position = new Position("Developer", "Builds software", 2);
        host.Positions.Items.Add(position);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<PositionsList>();
        cut.WaitForAssertion(() => Assert.Contains("Developer", cut.Markup));

        cut.Find("button.btn-outline-danger").Click();
        cut.WaitForAssertion(() => Assert.Contains("No positions found.", cut.Markup));
        Assert.True(position.IsDeleted);
    }

    [Fact]
    public void PositionCreateCreatesAndValidates()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsWrite);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<PositionCreate>();
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.Contains("Position name is required.", cut.Markup));
        Assert.Empty(host.Positions.Items);

        cut.Find("#name").Change("Developer");
        cut.Find("#description").Change("Builds software");
        cut.Find("#level").Change("2");
        cut.Find("button[type=submit]").Click();

        cut.WaitForAssertion(() => Assert.Single(host.Positions.Items));
        Assert.Equal("Developer", host.Positions.Items[0].Name);
    }

    [Fact]
    public void PositionEditLoadsUpdatesAndHandlesNotFound()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsRead, PermissionCatalog.PositionsWrite);
        var position = new Position("Developer", "Builds software", 2);
        host.Positions.Items.Add(position);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<PositionEdit>(parameters => parameters.Add(component => component.Id, position.Id));
        cut.WaitForAssertion(() => Assert.Equal("Developer", cut.Find("#name").GetAttribute("value")));

        cut.Find("#name").Change("Senior Developer");
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.Equal("Senior Developer", position.Name));

        var missing = context.Render<PositionEdit>(parameters => parameters.Add(component => component.Id, Guid.NewGuid()));
        missing.WaitForAssertion(() => Assert.Contains("Position not found.", missing.Markup));
    }

    [Fact]
    public void DeletedPositionsListsAndRestores()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsExecute);
        var position = new Position("Developer", "Builds software", 2);
        position.SoftDelete(TestApplicationHost.UtcNow.UtcDateTime);
        host.Positions.Items.Add(position);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<DeletedPositions>();
        cut.WaitForAssertion(() => Assert.Contains("Developer", cut.Markup));

        cut.Find("button.btn-outline-success").Click();
        cut.WaitForAssertion(() => Assert.Contains("No deleted positions.", cut.Markup));
        Assert.False(position.IsDeleted);
    }

    [Fact]
    public void TimesheetPageCreatesAddsDeletesAndSubmits()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.TimesheetsRead, PermissionCatalog.TimesheetsWrite);
        var weekStart = StartOfWeek(DateTime.UtcNow.Date);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<Timesheets>();
        cut.WaitForAssertion(() => Assert.Contains("No timesheet for the week", cut.Markup));

        cut.Find("#create-timesheet").Click();
        cut.WaitForAssertion(() => Assert.Contains("Draft", cut.Markup));

        cut.Find("#work-date").Change(weekStart.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        cut.Find("#hours").Change("7.5");
        cut.Find("#description").Change("Development");
        cut.Find("#add-entry").Click();
        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Development", cut.Markup);
            Assert.Contains("7.5", cut.Markup);
        });

        cut.Find("button.btn-outline-danger").Click();
        cut.WaitForAssertion(() => Assert.Contains("No entries yet.", cut.Markup));

        cut.Find("#work-date").Change(weekStart.AddDays(2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        cut.Find("#hours").Change("8");
        cut.Find("#description").Change("Review");
        cut.Find("#add-entry").Click();
        cut.WaitForAssertion(() => Assert.Contains("Review", cut.Markup));

        cut.Find("#submit-timesheet").Click();
        cut.WaitForAssertion(() => Assert.Contains("Submitted", cut.Markup));
        Assert.Equal("Submitted", Assert.Single(host.Timesheets.Items).Status.Name);
        Assert.Equal("timesheets.submit", host.Audit.Entries[^1].Action);
    }

    [Fact]
    public void TimesheetPageBlocksUnauthorizedWriteAndHandlesErrors()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.TimesheetsRead);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<Timesheets>();
        cut.WaitForAssertion(() => Assert.Contains("No timesheet for the week", cut.Markup));
        cut.Find("#create-timesheet").Click();
        cut.WaitForAssertion(() =>
            Assert.Contains($"Permission '{PermissionCatalog.TimesheetsWrite}' is required.", cut.Markup));
        Assert.Empty(host.Timesheets.Items);
    }

    [Fact]
    public void TimesheetPageNavigatesWeeksAndShowsErrors()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.TimesheetsRead, PermissionCatalog.TimesheetsWrite);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<Timesheets>();
        cut.WaitForAssertion(() => Assert.Contains("No timesheet for the week", cut.Markup));
        var initialWeekLabel = cut.Find(".form-text").TextContent;

        cut.Find("#previous-week").Click();
        cut.WaitForAssertion(() => Assert.NotEqual(initialWeekLabel, cut.Find(".form-text").TextContent));
        cut.Find("#next-week").Click();
        cut.WaitForAssertion(() => Assert.Equal(initialWeekLabel, cut.Find(".form-text").TextContent));

        cut.Find("#create-timesheet").Click();
        cut.WaitForAssertion(() => Assert.Contains("Draft", cut.Markup));

        cut.Find("#submit-timesheet").Click();
        cut.WaitForAssertion(() =>
            Assert.Contains("Timesheet must have at least one entry before submission.", cut.Markup));

        cut.Find("#add-entry").Click();
        cut.WaitForAssertion(() => Assert.Contains("Entry description is required.", cut.Markup));
    }

    [Fact]
    public void TimesheetPageShowsLoadErrorAndBlocksDeleteAfterPermissionRevoked()
    {
        using (var host = new TestApplicationHost())
        {
            host.Authorize();

            using var context = new BunitContext();
            context.Services.AddSingleton(host.Mediator);

            var cut = context.Render<Timesheets>();
            cut.WaitForAssertion(() =>
                Assert.Contains($"Permission '{PermissionCatalog.TimesheetsRead}' is required.", cut.Markup));
        }

        using (var host = new TestApplicationHost())
        {
            var userId = host.Authorize(PermissionCatalog.TimesheetsRead, PermissionCatalog.TimesheetsWrite);
            var weekStart = StartOfWeek(DateTime.UtcNow.Date);
            var draft = host.TimesheetStatuses.Items.Single(status => status.Name == TimesheetStatusCatalog.Draft);
            var timesheet = new Timesheet(userId, weekStart, draft);
            timesheet.AddEntry(weekStart, 8m, "Development");
            host.Timesheets.Items.Add(timesheet);

            using var context = new BunitContext();
            context.Services.AddSingleton(host.Mediator);

            var cut = context.Render<Timesheets>();
            cut.WaitForAssertion(() => Assert.Contains("Development", cut.Markup));

            host.Permissions.Revoke(userId, PermissionCatalog.TimesheetsWrite);
            cut.Find("button.btn-outline-danger").Click();
            cut.WaitForAssertion(() =>
                Assert.Contains($"Permission '{PermissionCatalog.TimesheetsWrite}' is required.", cut.Markup));
            Assert.Single(timesheet.Entries);
        }
    }

    [Fact]
    public void TimesheetReviewListsApprovesAndRejectsSubmittedTimesheets()
    {
        using var host = new TestApplicationHost();
        var userId = host.Authorize(PermissionCatalog.TimesheetsExecute);
        var submitted = host.TimesheetStatuses.Items.Single(status => status.Name == TimesheetStatusCatalog.Submitted);
        var weekStart = StartOfWeek(DateTime.UtcNow.Date);
        var approved = new Timesheet(userId, weekStart, submitted);
        approved.AddEntry(weekStart, 8m, "Approved work");
        var rejected = new Timesheet(userId, weekStart.AddDays(-7), submitted);
        rejected.AddEntry(weekStart.AddDays(-7), 6m, "Rejected work");
        host.Timesheets.Items.AddRange([approved, rejected]);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<TimesheetReview>();
        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Approved work", cut.Markup);
            Assert.Contains("Rejected work", cut.Markup);
            Assert.Contains("user@example.com", cut.Markup);
        });

        cut.FindAll("button.btn-success")[0].Click();
        cut.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("Approved work", cut.Markup);
            Assert.Contains("Rejected work", cut.Markup);
        });
        Assert.Equal(TimesheetStatusCatalog.Approved, approved.Status.Name);

        cut.Find("button.btn-outline-danger").Click();
        cut.WaitForAssertion(() => Assert.Contains("No submitted timesheets.", cut.Markup));
        Assert.Equal(TimesheetStatusCatalog.Rejected, rejected.Status.Name);
        Assert.Equal("timesheets.reject", host.Audit.Entries[^1].Action);
    }

    [Fact]
    public void TimesheetReviewHandlesEmptyEntriesAndActionErrors()
    {
        using var host = new TestApplicationHost();
        var userId = host.Authorize(PermissionCatalog.TimesheetsExecute);
        var submitted = host.TimesheetStatuses.Items.Single(status => status.Name == TimesheetStatusCatalog.Submitted);
        var timesheet = new Timesheet(userId, StartOfWeek(DateTime.UtcNow.Date), submitted);
        host.Timesheets.Items.Add(timesheet);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<TimesheetReview>();
        cut.WaitForAssertion(() => Assert.Contains("No entries.", cut.Markup));

        host.Permissions.Revoke(userId, PermissionCatalog.TimesheetsExecute);
        cut.Find("button.btn-success").Click();
        cut.WaitForAssertion(() => Assert.Contains(
            $"Permission '{PermissionCatalog.TimesheetsExecute}' is required.",
            cut.Markup));
        cut.Find("button.btn-outline-danger").Click();
        cut.WaitForAssertion(() => Assert.Equal(
            2,
            host.Audit.Entries.Count(entry => entry.Action == "authorization.denied")));
        Assert.Equal(TimesheetStatusCatalog.Submitted, timesheet.Status.Name);
    }

    [Fact]
    public void TimesheetReviewBlocksWithoutExecutePermission()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.TimesheetsRead);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<TimesheetReview>();
        cut.WaitForAssertion(() =>
            Assert.Contains($"Permission '{PermissionCatalog.TimesheetsExecute}' is required.", cut.Markup));
    }

    private static DateTime StartOfWeek(DateTime date)
    {
        var offset = ((int)date.DayOfWeek + 6) % 7;
        return DateTime.SpecifyKind(date.Date.AddDays(-offset), DateTimeKind.Utc);
    }

    [Fact]
    public void RedirectToLoginNavigatesToLoginPage()
    {
        using var context = new BunitContext();
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("positions");

        context.Render<RedirectToLogin>();

        Assert.Contains("/login?returnUrl=", navigation.Uri);
    }
}
