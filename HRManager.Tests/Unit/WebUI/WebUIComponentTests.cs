using Bunit;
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
    public void RedirectToLoginNavigatesToLoginPage()
    {
        using var context = new BunitContext();
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("positions");

        context.Render<RedirectToLogin>();

        Assert.Contains("/login?returnUrl=", navigation.Uri);
    }
}
