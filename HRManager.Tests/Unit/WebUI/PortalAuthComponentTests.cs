using Bunit;
using HRManager.Application.Common;
using HRManager.WebUI.Components.Pages;
using HRManager.WebUI.Identity;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.Tests.Unit.WebUI;

[Trait("Category", "Unit")]
public class PortalAuthComponentTests
{
    [Fact]
    public void LoginShowsValidationErrorAndInvalidCredentialsError()
    {
        var authentication = new FakePortalAuthentication();
        using var context = new BunitContext();
        context.Services.AddSingleton<IPortalAuthentication>(authentication);

        var cut = context.Render<Login>();
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.Contains("Email and password are required.", cut.Markup));

        cut.Find("#email").Change("jane@example.com");
        cut.Find("#password").Change("wrong");
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.Contains("Invalid email or password.", cut.Markup));
        Assert.Equal(("jane@example.com", "wrong"), authentication.LastCredentials);
    }

    [Fact]
    public void LoginRedirectsToReturnUrlOrPositions()
    {
        var authentication = new FakePortalAuthentication { Result = true };
        using var context = new BunitContext();
        context.Services.AddSingleton<IPortalAuthentication>(authentication);
        var navigation = context.Services.GetRequiredService<NavigationManager>();

        navigation.NavigateTo("/login?returnUrl=%2Fpositions%2Fdeleted");
        var cut = context.Render<Login>();
        cut.Find("#email").Change("jane@example.com");
        cut.Find("#password").Change("Password1!");
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.EndsWith("/positions/deleted", navigation.Uri));

        navigation.NavigateTo("/login?returnUrl=%2F%2Fevil.example");
        var cut2 = context.Render<Login>();
        cut2.Find("#email").Change("jane@example.com");
        cut2.Find("#password").Change("Password1!");
        cut2.Find("button[type=submit]").Click();
        cut2.WaitForAssertion(() => Assert.EndsWith("/positions", navigation.Uri));
    }

    [Fact]
    public void LogoutSignsOutAndRedirectsToLogin()
    {
        var authentication = new FakePortalAuthentication();
        using var context = new BunitContext();
        context.Services.AddSingleton<IPortalAuthentication>(authentication);
        var navigation = context.Services.GetRequiredService<NavigationManager>();

        var cut = context.Render<Logout>();
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.True(authentication.SignedOut));
        Assert.EndsWith("/login", navigation.Uri);
    }

    [Fact]
    public void ErrorAndNotFoundPagesRender()
    {
        using var context = new BunitContext();

        Assert.Contains("An error occurred", context.Render<Error>().Markup);
        Assert.Contains("Not Found", context.Render<NotFound>().Markup);
    }

    private sealed class FakePortalAuthentication : IPortalAuthentication
    {
        public bool Result { get; set; }
        public bool SignedOut { get; private set; }
        public (string? Email, string? Password) LastCredentials { get; private set; }

        public Task<bool> SignInAsync(string email, string password)
        {
            LastCredentials = (email, password);
            return Task.FromResult(Result);
        }

        public Task SignOutAsync()
        {
            SignedOut = true;
            return Task.CompletedTask;
        }
    }
}
