using Bunit;
using HRManager.Application.Auth;
using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Infrastructure.Identity;
using HRManager.Tests.Support;
using HRManager.WebUI.Components.Pages;
using HRManager.WebUI.Identity;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.Tests.Unit.WebUI;

[Trait("Category", "Unit")]
public class PortalAuthComponentTests
{
    [Fact]
    public void LoginShowsValidationErrorAndInvalidCredentialsError()
    {
        var authentication = new FakePortalAuthentication
        {
            Result = Result.Unauthorized("Invalid email or password.")
        };
        using var context = new BunitContext();
        context.Services.AddSingleton<IPortalAuthentication>(authentication);
        context.Services.AddSingleton(CreateTestAccounts(enabled: false));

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
        var authentication = new FakePortalAuthentication { Result = Result.Success() };
        using var context = new BunitContext();
        context.Services.AddSingleton<IPortalAuthentication>(authentication);
        context.Services.AddSingleton(CreateTestAccounts(enabled: false));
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
        cut2.WaitForAssertion(() => Assert.EndsWith("/", navigation.Uri));
    }

    [Fact]
    public void LoginShowsExternalErrorAndLinks()
    {
        var authentication = new FakePortalAuthentication();
        using var context = new BunitContext();
        context.Services.AddSingleton<IPortalAuthentication>(authentication);
        context.Services.AddSingleton(CreateTestAccounts(enabled: false));
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/login?error=External+sign-in+failed.");

        var cut = context.Render<Login>();
        Assert.Contains("External sign-in failed.", cut.Markup);
        Assert.Contains("/register", cut.Markup);
        Assert.Contains("/auth/external/google/login", cut.Markup);
        Assert.Contains("/auth/external/openidconnect/login", cut.Markup);
    }

    [Fact]
    public void LoginShowsTestAccountCredentialsOnlyWhenEnabled()
    {
        var authentication = new FakePortalAuthentication();
        using (var context = new BunitContext())
        {
            context.Services.AddSingleton<IPortalAuthentication>(authentication);
            context.Services.AddSingleton(CreateTestAccounts(enabled: true));

            var cut = context.Render<Login>();

            Assert.Contains("id=\"test-accounts\"", cut.Markup);
            foreach (var account in TestUserCatalog.Accounts)
            {
                Assert.Contains(account.Role, cut.Markup);
                Assert.Contains(account.Email, cut.Markup);
                Assert.Contains(account.Password, cut.Markup);
            }
        }

        using (var context = new BunitContext())
        {
            context.Services.AddSingleton<IPortalAuthentication>(authentication);
            context.Services.AddSingleton(CreateTestAccounts(enabled: false));

            var cut = context.Render<Login>();

            Assert.DoesNotContain("id=\"test-accounts\"", cut.Markup);
            Assert.DoesNotContain(TestUserCatalog.Accounts[0].Email, cut.Markup);
        }
    }

    private static TestAccountDirectory CreateTestAccounts(bool enabled)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seed:TestUsers"] = enabled ? "true" : "false"
            })
            .Build();
        return new TestAccountDirectory(configuration);
    }

    [Fact]
    public void RegisterValidatesAndCreatesAccountWithConsent()
    {
        using var host = new TestApplicationHost();
        var authentication = new FakePortalAuthentication();
        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);
        context.Services.AddSingleton<IPortalAuthentication>(authentication);
        var navigation = context.Services.GetRequiredService<NavigationManager>();

        var cut = context.Render<Register>();
        Assert.Contains(PrivacyNoticeCatalog.CurrentVersion, cut.Markup);
        Assert.Contains("/auth/external/google", cut.Markup);
        Assert.Contains("/auth/external/openidconnect", cut.Markup);
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.Contains("Privacy notice consent is required.", cut.Markup));

        cut.Find("#email").Change("new@example.com");
        cut.Find("#display-name").Change("New User");
        cut.Find("#password").Change("Password1!");
        cut.Find("#confirm-password").Change("Password1!");
        cut.Find("#privacy-consent").Change(true);
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.EndsWith("/", navigation.Uri));

        var account = Assert.Single(host.Accounts.Accounts);
        Assert.Equal("new@example.com", account.Email);
        Assert.Equal("New User", account.DisplayName);
        Assert.Contains(PermissionCatalog.ProspectRole, account.Roles);
        Assert.Equal(authentication.SignedInUserId, account.UserId);
        Assert.Equal("PrivacyNotice", Assert.Single(host.Accounts.Consents).TypeName);
    }

    [Fact]
    public void RegisterShowsConflictAndHandlesFailedAutoSignIn()
    {
        using var host = new TestApplicationHost();
        host.Accounts.AddAccount("taken@example.com", "Password1!");
        var authentication = new FakePortalAuthentication { SignInByUserIdResult = false };
        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);
        context.Services.AddSingleton<IPortalAuthentication>(authentication);
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/register?error=External+provider+is+not+configured.");

        var cut = context.Render<Register>();
        Assert.Contains("External provider is not configured.", cut.Markup);
        cut.Find("#email").Change("taken@example.com");
        cut.Find("#password").Change("Password1!");
        cut.Find("#confirm-password").Change("Password1!");
        cut.Find("#privacy-consent").Change(true);
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.Contains("An account with this email already exists.", cut.Markup));

        cut.Find("#email").Change("fresh@example.com");
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.EndsWith("/login", navigation.Uri));
    }

    [Fact]
    public void SetupPasswordCompletesExternalRegistration()
    {
        using var host = new TestApplicationHost();
        var account = host.Accounts.AddAccount("external@example.com", password: null, emailConfirmed: true);
        host.Accounts.PendingSetups.Add(account.UserId);
        host.Accounts.SetSetupToken(account.UserId, "valid-token");
        var authentication = new FakePortalAuthentication();
        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);
        context.Services.AddSingleton<IPortalAuthentication>(authentication);
        var navigation = context.Services.GetRequiredService<NavigationManager>();

        navigation.NavigateTo("/setup-password?email=external%40example.com&token=valid-token");
        var cut = context.Render<SetupPassword>();
        Assert.Contains("Set your password", cut.Markup);

        cut.Find("#password").Change("Password1!");
        cut.Find("#confirm-password").Change("Password2!");
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.Contains("Passwords do not match.", cut.Markup));

        cut.Find("#password").Change("NewPassword1!");
        cut.Find("#confirm-password").Change("NewPassword1!");
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.EndsWith("/", navigation.Uri));
        Assert.Equal("NewPassword1!", account.Password);
        Assert.Empty(host.Accounts.PendingSetups);
        Assert.Equal(account.UserId, authentication.SignedInUserId);
        Assert.Equal("auth.password.setup", host.Audit.Entries[^1].Action);
    }

    [Fact]
    public void SetupPasswordShowsErrorsAndHandlesFailedAutoSignIn()
    {
        using var host = new TestApplicationHost();
        var account = host.Accounts.AddAccount("external@example.com", password: null);
        host.Accounts.PendingSetups.Add(account.UserId);
        host.Accounts.SetSetupToken(account.UserId, "valid-token");
        var authentication = new FakePortalAuthentication { SignInByUserIdResult = false };
        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);
        context.Services.AddSingleton<IPortalAuthentication>(authentication);
        var navigation = context.Services.GetRequiredService<NavigationManager>();

        navigation.NavigateTo("/setup-password?email=external%40example.com&token=bad-token");
        var cut = context.Render<SetupPassword>();
        cut.Find("#password").Change("Password1!");
        cut.Find("#confirm-password").Change("Password1!");
        cut.Find("button[type=submit]").Click();
        cut.WaitForAssertion(() => Assert.Contains("Invalid or expired password setup token.", cut.Markup));
        Assert.True(account.UserId != Guid.Empty);

        account.Password = null;
        host.Accounts.SetSetupToken(account.UserId, "new-token");
        navigation.NavigateTo("/setup-password?email=external%40example.com&token=new-token");
        var cut2 = context.Render<SetupPassword>();
        cut2.Find("#password").Change("Password1!");
        cut2.Find("#confirm-password").Change("Password1!");
        cut2.Find("button[type=submit]").Click();
        cut2.WaitForAssertion(() => Assert.EndsWith("/login", navigation.Uri));
    }

    [Fact]
    public void PrivacyPageRendersNotice()
    {
        using var context = new BunitContext();

        var cut = context.Render<Privacy>();
        Assert.Contains("Privacy Notice", cut.Markup);
        Assert.Contains(PrivacyNoticeCatalog.CurrentVersion, cut.Markup);
        Assert.Contains("Data minimisation", cut.Markup);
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
        public Result Result { get; set; } = Result.Success();
        public bool SignInByUserIdResult { get; set; } = true;
        public bool SignedOut { get; private set; }
        public Guid? SignedInUserId { get; private set; }
        public (string? Email, string? Password) LastCredentials { get; private set; }

        public Task<Result> SignInAsync(string email, string password)
        {
            LastCredentials = (email, password);
            return Task.FromResult(Result);
        }

        public Task<bool> SignInByUserIdAsync(Guid userId)
        {
            SignedInUserId = userId;
            return Task.FromResult(SignInByUserIdResult);
        }

        public Task SignOutAsync()
        {
            SignedOut = true;
            return Task.CompletedTask;
        }
    }
}
