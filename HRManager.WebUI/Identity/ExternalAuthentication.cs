using System.Security.Claims;
using HRManager.Application.Auth;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.WebUI.Identity;

public sealed record ExternalClaims(string Subject, string Email, string? DisplayName, bool EmailVerified);

public static class ExternalAuthenticationProcessor
{
    public const string ConsentCookieName = "hrmanager.external-consent";

    public static string? ResolveScheme(string? provider)
    {
        return IdentityProviderCatalog.Normalize(provider) switch
        {
            IdentityProviderCatalog.Google => GoogleDefaults.AuthenticationScheme,
            IdentityProviderCatalog.OpenIdConnect => OpenIdConnectDefaults.AuthenticationScheme,
            _ => null
        };
    }

    public static bool IsConfigured(IConfiguration configuration, string? provider)
    {
        var normalized = IdentityProviderCatalog.Normalize(provider);
        if (normalized == IdentityProviderCatalog.Google)
        {
            return !string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientId"])
                && !string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientSecret"]);
        }

        if (normalized == IdentityProviderCatalog.OpenIdConnect)
        {
            return !string.IsNullOrWhiteSpace(configuration["Authentication:OpenIdConnect:Authority"])
                && !string.IsNullOrWhiteSpace(configuration["Authentication:OpenIdConnect:ClientId"])
                && !string.IsNullOrWhiteSpace(configuration["Authentication:OpenIdConnect:ClientSecret"]);
        }

        return false;
    }

    public static ExternalClaims ReadClaims(ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub")
            ?? string.Empty;
        var email = principal.FindFirstValue(ClaimTypes.Email)
            ?? principal.FindFirstValue("email")
            ?? string.Empty;
        var displayName = principal.FindFirstValue(ClaimTypes.Name)
            ?? principal.FindFirstValue("name");
        var emailVerifiedClaim = principal.FindFirstValue("email_verified");
        var emailVerified = bool.TryParse(emailVerifiedClaim, out var verified) && verified;
        return new ExternalClaims(subject, email, displayName, emailVerified);
    }
}

public static class ExternalAuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapExternalAuthenticationEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/auth/external/{provider}", HandleRegistrationStartAsync);
        endpoints.MapGet("/auth/external/{provider}/login", HandleLoginStart);
        endpoints.MapGet("/auth/external/{provider}/complete", HandleCompleteAsync);
        return endpoints;
    }

    internal static async Task<IResult> HandleRegistrationStartAsync(
        string provider,
        HttpContext context,
        IConfiguration configuration)
    {
        var scheme = ExternalAuthenticationProcessor.ResolveScheme(provider);
        if (scheme is null || !ExternalAuthenticationProcessor.IsConfigured(configuration, provider))
            return Results.Redirect("/register?error=External+provider+is+not+configured.");

        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        var consentAccepted = string.Equals(form["consent"], "true", StringComparison.OrdinalIgnoreCase);
        var consentVersion = form["consentVersion"].ToString();
        if (!consentAccepted
            || !string.Equals(
                consentVersion,
                PrivacyNoticeCatalog.CurrentVersion,
                StringComparison.Ordinal))
        {
            return Results.Redirect("/register?error=Privacy+notice+consent+is+required.");
        }

        context.Response.Cookies.Append(
            ExternalAuthenticationProcessor.ConsentCookieName,
            PrivacyNoticeCatalog.CurrentVersion,
            CreateConsentCookieOptions(context.Request.IsHttps));

        return Results.Challenge(
            new AuthenticationProperties
            {
                RedirectUri = $"/auth/external/{provider}/complete"
            },
            [scheme]);
    }

    internal static IResult HandleLoginStart(
        string provider,
        HttpContext context,
        IConfiguration configuration)
    {
        var scheme = ExternalAuthenticationProcessor.ResolveScheme(provider);
        if (scheme is null || !ExternalAuthenticationProcessor.IsConfigured(configuration, provider))
            return Results.Redirect("/login?error=External+provider+is+not+configured.");

        context.Response.Cookies.Delete(
            ExternalAuthenticationProcessor.ConsentCookieName,
            CreateConsentCookieOptions(context.Request.IsHttps));

        return Results.Challenge(
            new AuthenticationProperties
            {
                RedirectUri = $"/auth/external/{provider}/complete"
            },
            [scheme]);
    }

    internal static async Task<IResult> HandleCompleteAsync(
        string provider,
        HttpContext context)
    {
        var authentication = await context.AuthenticateAsync(IdentityConstants.ExternalScheme);
        if (!authentication.Succeeded || authentication.Principal is null)
            return Results.Redirect("/login?error=External+sign-in+failed.");

        var claims = ExternalAuthenticationProcessor.ReadClaims(authentication.Principal);
        await context.SignOutAsync(IdentityConstants.ExternalScheme);

        var consentVersion = context.Request.Cookies[ExternalAuthenticationProcessor.ConsentCookieName]
            ?? string.Empty;
        context.Response.Cookies.Delete(
            ExternalAuthenticationProcessor.ConsentCookieName,
            CreateConsentCookieOptions(context.Request.IsHttps));

        var mediator = context.RequestServices.GetRequiredService<IMediator>();
        var result = await mediator.Send(
            new CompleteExternalAuthenticationCommand
            {
                Provider = provider,
                Subject = claims.Subject,
                Email = claims.Email,
                DisplayName = claims.DisplayName,
                EmailVerified = claims.EmailVerified,
                PrivacyNoticeAccepted = !string.IsNullOrWhiteSpace(consentVersion),
                PrivacyNoticeVersion = consentVersion
            },
            context.RequestAborted);
        if (!result.IsSuccess || result.Value is null)
        {
            var message = result.Errors.Count > 0 ? result.Errors[0].Message : "External sign-in failed.";
            return Results.Redirect($"/login?error={Uri.EscapeDataString(message)}");
        }

        if (result.Value.RequiresPasswordSetup)
        {
            var token = Uri.EscapeDataString(result.Value.PasswordSetupToken ?? string.Empty);
            var email = Uri.EscapeDataString(result.Value.Email);
            return Results.Redirect($"/setup-password?email={email}&token={token}");
        }

        var authenticationService = context.RequestServices.GetRequiredService<IPortalAuthentication>();
        if (!await authenticationService.SignInByUserIdAsync(result.Value.UserId))
            return Results.Redirect("/login?error=External+sign-in+failed.");

        return Results.Redirect("/positions");
    }

    private static CookieOptions CreateConsentCookieOptions(bool isHttps) =>
        new()
        {
            HttpOnly = true,
            Secure = isHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            MaxAge = TimeSpan.FromMinutes(10)
        };
}
