using System.Security.Claims;
using HRManager.Application.Auth;
using HRManager.Application.Common;
using HRManager.Tests.Support;
using HRManager.WebUI.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;

namespace HRManager.Tests.Unit.WebUI;

[Trait("Category", "Unit")]
public class ExternalAuthenticationEndpointTests
{
    [Fact]
    public async Task RegistrationStartRedirectsWhenUnconfiguredOrConsentIsInvalid()
    {
        var context = CreateContext(out _);
        var result = await ExternalAuthenticationEndpoints.HandleRegistrationStartAsync(
            "unknown",
            context,
            EmptyConfiguration());
        await result.ExecuteAsync(context);
        Assert.Equal("/register?error=External+provider+is+not+configured.", context.Response.Headers.Location);

        context = CreateContext(out _);
        result = await ExternalAuthenticationEndpoints.HandleRegistrationStartAsync(
            "google",
            context,
            EmptyConfiguration());
        await result.ExecuteAsync(context);
        Assert.Equal("/register?error=External+provider+is+not+configured.", context.Response.Headers.Location);

        context = CreateContext(out _);
        context.Request.Form = new FormCollection(new Dictionary<string, StringValues>
        {
            ["consent"] = "false",
            ["consentVersion"] = PrivacyNoticeCatalog.CurrentVersion
        });
        result = await ExternalAuthenticationEndpoints.HandleRegistrationStartAsync(
            "google",
            context,
            GoogleConfiguration());
        await result.ExecuteAsync(context);
        Assert.Equal("/register?error=Privacy+notice+consent+is+required.", context.Response.Headers.Location);

        context = CreateContext(out _);
        context.Request.Form = new FormCollection(new Dictionary<string, StringValues>
        {
            ["consent"] = "true",
            ["consentVersion"] = "old-version"
        });
        result = await ExternalAuthenticationEndpoints.HandleRegistrationStartAsync(
            "google",
            context,
            GoogleConfiguration());
        await result.ExecuteAsync(context);
        Assert.Equal("/register?error=Privacy+notice+consent+is+required.", context.Response.Headers.Location);
    }

    [Theory]
    [InlineData("google", "Google")]
    [InlineData("openidconnect", "OpenIdConnect")]
    public async Task RegistrationStartChallengesConfiguredProviderAndStoresConsent(
        string routeProvider,
        string expectedScheme)
    {
        var context = CreateContext(out var auth, https: true);
        context.Request.Form = new FormCollection(new Dictionary<string, StringValues>
        {
            ["consent"] = "true",
            ["consentVersion"] = PrivacyNoticeCatalog.CurrentVersion
        });

        var result = await ExternalAuthenticationEndpoints.HandleRegistrationStartAsync(
            routeProvider,
            context,
            routeProvider == "google" ? GoogleConfiguration() : OpenIdConnectConfiguration());
        await result.ExecuteAsync(context);

        var challenge = Assert.Single(auth.Challenges);
        Assert.Equal(expectedScheme, challenge.Scheme);
        Assert.Equal($"/auth/external/{routeProvider}/complete", challenge.Properties?.RedirectUri);
        var cookie = Assert.Single(context.Response.Headers.SetCookie);
        Assert.Contains($"{ExternalAuthenticationProcessor.ConsentCookieName}={PrivacyNoticeCatalog.CurrentVersion}", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoginStartChallengesConfiguredProviderAndClearsConsent()
    {
        var context = CreateContext(out var auth, https: false);
        var result = ExternalAuthenticationEndpoints.HandleLoginStart(
            "unknown",
            context,
            EmptyConfiguration());
        await result.ExecuteAsync(context);
        Assert.Equal("/login?error=External+provider+is+not+configured.", context.Response.Headers.Location);

        context = CreateContext(out auth, https: false);
        context.Request.Headers.Cookie =
            $"{ExternalAuthenticationProcessor.ConsentCookieName}={PrivacyNoticeCatalog.CurrentVersion}";
        result = ExternalAuthenticationEndpoints.HandleLoginStart(
            "google",
            context,
            GoogleConfiguration());
        await result.ExecuteAsync(context);

        var challenge = Assert.Single(auth.Challenges);
        Assert.Equal("Google", challenge.Scheme);
        Assert.Equal("/auth/external/google/complete", challenge.Properties?.RedirectUri);
        var cookie = Assert.Single(context.Response.Headers.SetCookie);
        Assert.Contains(ExternalAuthenticationProcessor.ConsentCookieName, cookie);
        Assert.Contains("expires=Thu, 01 Jan 1970", cookie);
    }

    [Fact]
    public async Task CompleteRedirectsToLoginWhenExternalAuthenticationFailed()
    {
        var context = CreateContext(out var auth);
        var result = await ExternalAuthenticationEndpoints.HandleCompleteAsync("google", context);
        await result.ExecuteAsync(context);

        Assert.Equal("/login?error=External+sign-in+failed.", context.Response.Headers.Location);
        Assert.Empty(auth.SignOutSchemes);
        Assert.Equal(0, context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public async Task CompleteRegistersExternalUserAndRedirectsToPasswordSetup()
    {
        using var host = new TestApplicationHost();
        var portal = new FakePortalAuthentication();
        var context = CreateContext(out var auth, host, portal);
        auth.AuthenticateResult = ExternalTicket(
            "google-subject",
            "external@example.com",
            "External User",
            "true");
        context.Request.Headers.Cookie =
            $"{ExternalAuthenticationProcessor.ConsentCookieName}={PrivacyNoticeCatalog.CurrentVersion}";

        var result = await ExternalAuthenticationEndpoints.HandleCompleteAsync("google", context);
        await result.ExecuteAsync(context);

        var location = context.Response.Headers.Location.ToString();
        Assert.StartsWith("/setup-password?email=external%40example.com&token=", location);
        Assert.Equal(IdentityConstants.ExternalScheme, Assert.Single(auth.SignOutSchemes));
        var cookie = Assert.Single(context.Response.Headers.SetCookie);
        Assert.Contains("expires=Thu, 01 Jan 1970", cookie);
        var account = Assert.Single(host.Accounts.Accounts);
        Assert.Equal("external@example.com", account.Email);
        Assert.Contains(account.UserId, host.Accounts.PendingSetups);
        Assert.Equal(IdentityProviderCatalog.Google, Assert.Single(host.Accounts.ExternalIdentities).ProviderName);
        Assert.Empty(portal.SignedInUserIds);
    }

    [Fact]
    public async Task CompleteSignsInLinkedExistingUser()
    {
        using var host = new TestApplicationHost();
        var existing = host.Accounts.AddAccount("linked@example.com", "Password1!", "Linked");
        var consentType = Assert.Single(host.AuthLookups.ConsentTypes);
        host.Accounts.Consents.Add(new StoredConsent(
            existing.UserId,
            consentType.Id,
            consentType.Name,
            PrivacyNoticeCatalog.CurrentVersion,
            TestApplicationHost.UtcNow.UtcDateTime));
        var portal = new FakePortalAuthentication();
        var context = CreateContext(out var auth, host, portal);
        auth.AuthenticateResult = ExternalTicket(
            "linked-subject",
            "linked@example.com",
            "Linked",
            "true");
        context.Request.Headers.Cookie =
            $"{ExternalAuthenticationProcessor.ConsentCookieName}={PrivacyNoticeCatalog.CurrentVersion}";

        var result = await ExternalAuthenticationEndpoints.HandleCompleteAsync("google", context);
        await result.ExecuteAsync(context);

        Assert.Equal("/positions", context.Response.Headers.Location);
        Assert.Equal(existing.UserId, Assert.Single(portal.SignedInUserIds));
        Assert.Equal("linked-subject", Assert.Single(host.Accounts.ExternalIdentities).Subject);
        Assert.Single(host.Accounts.Consents);
    }

    [Fact]
    public async Task CompleteRedirectsToLoginWhenSignInFails()
    {
        using var host = new TestApplicationHost();
        host.Accounts.AddAccount("linked@example.com", "Password1!", "Linked");
        var portal = new FakePortalAuthentication { SignInByUserIdResult = false };
        var context = CreateContext(out var auth, host, portal);
        auth.AuthenticateResult = ExternalTicket(
            "linked-subject",
            "linked@example.com",
            "Linked",
            "true");
        context.Request.Headers.Cookie =
            $"{ExternalAuthenticationProcessor.ConsentCookieName}={PrivacyNoticeCatalog.CurrentVersion}";

        var result = await ExternalAuthenticationEndpoints.HandleCompleteAsync("google", context);
        await result.ExecuteAsync(context);

        Assert.Equal("/login?error=External+sign-in+failed.", context.Response.Headers.Location);
        Assert.Empty(portal.SignedInUserIds);
    }

    [Fact]
    public async Task CompleteRedirectsToLoginWhenConsentOrMediatorFails()
    {
        using var host = new TestApplicationHost();
        var portal = new FakePortalAuthentication();
        var context = CreateContext(out var auth, host, portal);
        auth.AuthenticateResult = ExternalTicket(
            "subject",
            "new@example.com",
            null,
            "true");

        var result = await ExternalAuthenticationEndpoints.HandleCompleteAsync("google", context);
        await result.ExecuteAsync(context);
        Assert.Equal(
            $"/login?error={Uri.EscapeDataString("Privacy notice consent is required for registration.")}",
            context.Response.Headers.Location);

        context = CreateContext(out auth, host, portal);
        auth.AuthenticateResult = ExternalTicket(
            "subject",
            "invalid-email",
            null,
            "true");
        result = await ExternalAuthenticationEndpoints.HandleCompleteAsync("google", context);
        await result.ExecuteAsync(context);
        Assert.Equal(
            $"/login?error={Uri.EscapeDataString("Email address is invalid.")}",
            context.Response.Headers.Location);

        context = CreateContext(out auth, host, portal);
        auth.AuthenticateResult = ExternalTicket(
            "empty-result-subject",
            "empty@example.com",
            null,
            "true");
        context.Request.Headers.Cookie =
            $"{ExternalAuthenticationProcessor.ConsentCookieName}={PrivacyNoticeCatalog.CurrentVersion}";
        host.Accounts.NextCreateResult = Result.Failure<Guid>();
        result = await ExternalAuthenticationEndpoints.HandleCompleteAsync("google", context);
        await result.ExecuteAsync(context);
        Assert.Equal($"/login?error={Uri.EscapeDataString("External sign-in failed.")}", context.Response.Headers.Location);
    }

    private static DefaultHttpContext CreateContext(
        out FakeAuthenticationService authentication,
        bool https = false)
    {
        authentication = new FakeAuthenticationService();
        return CreateContext(authentication, https);
    }

    private static DefaultHttpContext CreateContext(
        out FakeAuthenticationService authentication,
        TestApplicationHost host,
        FakePortalAuthentication portal)
    {
        authentication = new FakeAuthenticationService();
        return CreateContext(authentication, https: false, host, portal);
    }

    private static DefaultHttpContext CreateContext(
        FakeAuthenticationService authentication,
        bool https,
        TestApplicationHost? host = null,
        FakePortalAuthentication? portal = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IAuthenticationService>(authentication);
        if (host is not null)
            services.AddSingleton(host.Mediator);
        if (portal is not null)
            services.AddSingleton<IPortalAuthentication>(portal);

        var context = new DefaultHttpContext
        {
            RequestServices = services.BuildServiceProvider()
        };
        if (https)
            context.Request.Scheme = "https";
        return context;
    }

    private static IConfiguration EmptyConfiguration() =>
        new ConfigurationBuilder().Build();

    private static IConfiguration GoogleConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:Google:ClientId"] = "client",
            ["Authentication:Google:ClientSecret"] = "secret"
        }).Build();

    private static IConfiguration OpenIdConnectConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:OpenIdConnect:Authority"] = "https://issuer.example.com",
            ["Authentication:OpenIdConnect:ClientId"] = "client",
            ["Authentication:OpenIdConnect:ClientSecret"] = "secret"
        }).Build();

    private static AuthenticateResult ExternalTicket(
        string subject,
        string email,
        string? name,
        string? emailVerified)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, subject),
            new(ClaimTypes.Email, email)
        };
        if (name is not null)
            claims.Add(new Claim(ClaimTypes.Name, name));
        if (emailVerified is not null)
            claims.Add(new Claim("email_verified", emailVerified));
        return AuthenticateResult.Success(
            new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity(claims, "External")),
                IdentityConstants.ExternalScheme));
    }

    private sealed class FakePortalAuthentication : IPortalAuthentication
    {
        public bool SignInByUserIdResult { get; set; } = true;
        public List<Guid> SignedInUserIds { get; } = [];

        public Task<Result> SignInAsync(string email, string password) =>
            Task.FromResult(Result.Success());

        public Task<bool> SignInByUserIdAsync(Guid userId)
        {
            if (!SignInByUserIdResult)
                return Task.FromResult(false);

            SignedInUserIds.Add(userId);
            return Task.FromResult(true);
        }

        public Task SignOutAsync() => Task.CompletedTask;
    }

    private sealed class FakeAuthenticationService : IAuthenticationService
    {
        public AuthenticateResult AuthenticateResult { get; set; } = AuthenticateResult.NoResult();
        public List<(string Scheme, AuthenticationProperties? Properties)> Challenges { get; } = [];
        public List<string> SignOutSchemes { get; } = [];

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
            Task.FromResult(AuthenticateResult);

        public Task ChallengeAsync(
            HttpContext context,
            string? scheme,
            AuthenticationProperties? properties)
        {
            Challenges.Add((scheme ?? string.Empty, properties));
            return Task.CompletedTask;
        }

        public Task ForbidAsync(
            HttpContext context,
            string? scheme,
            AuthenticationProperties? properties) => Task.CompletedTask;

        public Task SignInAsync(
            HttpContext context,
            string? scheme,
            ClaimsPrincipal principal,
            AuthenticationProperties? properties) => Task.CompletedTask;

        public Task SignOutAsync(
            HttpContext context,
            string? scheme,
            AuthenticationProperties? properties)
        {
            SignOutSchemes.Add(scheme ?? string.Empty);
            return Task.CompletedTask;
        }
    }
}
