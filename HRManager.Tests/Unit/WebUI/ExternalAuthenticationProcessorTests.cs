using System.Security.Claims;
using HRManager.WebUI.Identity;
using Microsoft.Extensions.Configuration;

namespace HRManager.Tests.Unit.WebUI;

[Trait("Category", "Unit")]
public class ExternalAuthenticationProcessorTests
{
    [Fact]
    public void ResolvesSchemesAndConfiguration()
    {
        Assert.Equal("Google", ExternalAuthenticationProcessor.ResolveScheme("google"));
        Assert.Equal("OpenIdConnect", ExternalAuthenticationProcessor.ResolveScheme("openid"));
        Assert.Null(ExternalAuthenticationProcessor.ResolveScheme("other"));
        Assert.Null(ExternalAuthenticationProcessor.ResolveScheme(null));
        Assert.Equal("OpenIdConnect", ExternalAuthenticationProcessor.ResolveScheme(" OPENIDCONNECT "));

        Assert.False(ExternalAuthenticationProcessor.IsConfigured(EmptyConfiguration(), "google"));
        Assert.True(ExternalAuthenticationProcessor.IsConfigured(
            Configuration(new Dictionary<string, string?>
            {
                ["Authentication:Google:ClientId"] = "client",
                ["Authentication:Google:ClientSecret"] = "secret"
            }),
            "google"));
        Assert.True(ExternalAuthenticationProcessor.IsConfigured(
            Configuration(new Dictionary<string, string?>
            {
                ["Authentication:OpenIdConnect:Authority"] = "https://issuer.example.com",
                ["Authentication:OpenIdConnect:ClientId"] = "client",
                ["Authentication:OpenIdConnect:ClientSecret"] = "secret"
            }),
            "openidconnect"));
        Assert.False(ExternalAuthenticationProcessor.IsConfigured(EmptyConfiguration(), "unknown"));
        Assert.False(ExternalAuthenticationProcessor.IsConfigured(EmptyConfiguration(), null));
        Assert.False(ExternalAuthenticationProcessor.IsConfigured(
            Configuration(new Dictionary<string, string?>
            {
                ["Authentication:Google:ClientId"] = "client"
            }),
            "google"));
        Assert.False(ExternalAuthenticationProcessor.IsConfigured(
            Configuration(new Dictionary<string, string?>
            {
                ["Authentication:OpenIdConnect:Authority"] = "https://issuer.example.com"
            }),
            "openidconnect"));
    }

    [Fact]
    public void ReadsClaimsFromPrincipal()
    {
        var standard = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "subject-1"),
                new Claim(ClaimTypes.Email, "user@example.com"),
                new Claim(ClaimTypes.Name, "User"),
                new Claim("email_verified", "true")
            ],
            "Test"));
        var claims = ExternalAuthenticationProcessor.ReadClaims(standard);
        Assert.Equal("subject-1", claims.Subject);
        Assert.Equal("user@example.com", claims.Email);
        Assert.Equal("User", claims.DisplayName);
        Assert.True(claims.EmailVerified);

        var alternative = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("sub", "subject-2"),
                new Claim("email", "alt@example.com"),
                new Claim("name", "Alt"),
                new Claim("email_verified", "not-a-bool")
            ],
            "Test"));
        var altClaims = ExternalAuthenticationProcessor.ReadClaims(alternative);
        Assert.Equal("subject-2", altClaims.Subject);
        Assert.Equal("alt@example.com", altClaims.Email);
        Assert.Equal("Alt", altClaims.DisplayName);
        Assert.False(altClaims.EmailVerified);

        var unverified = ExternalAuthenticationProcessor.ReadClaims(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("email_verified", "false")],
            "Test")));
        Assert.False(unverified.EmailVerified);

        var empty = ExternalAuthenticationProcessor.ReadClaims(new ClaimsPrincipal());
        Assert.Equal(string.Empty, empty.Subject);
        Assert.Equal(string.Empty, empty.Email);
        Assert.Null(empty.DisplayName);
        Assert.False(empty.EmailVerified);
    }

    private static IConfiguration EmptyConfiguration() =>
        new ConfigurationBuilder().Build();

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
