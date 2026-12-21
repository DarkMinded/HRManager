using System.Security.Claims;
using HRManager.Application.Common;
using Microsoft.AspNetCore.Components.Authorization;

namespace HRManager.WebUI.Identity;

public sealed class BlazorCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly AuthenticationStateProvider _authenticationStateProvider;

    public BlazorCurrentUser(
        IHttpContextAccessor httpContextAccessor,
        AuthenticationStateProvider authenticationStateProvider)
    {
        _httpContextAccessor = httpContextAccessor;
        _authenticationStateProvider = authenticationStateProvider;
    }

    public Guid? UserId
    {
        get
        {
            var value = GetPrincipal().FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var userId) ? userId : null;
        }
    }

    public string? UserName => GetPrincipal().Identity?.Name;

    public bool IsAuthenticated => GetPrincipal().Identity?.IsAuthenticated == true;

    private ClaimsPrincipal GetPrincipal()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext?.User.Identity?.IsAuthenticated == true)
            return httpContext.User;

        try
        {
            return _authenticationStateProvider.GetAuthenticationStateAsync().GetAwaiter().GetResult().User;
        }
        catch (InvalidOperationException)
        {
            return new ClaimsPrincipal(new ClaimsIdentity());
        }
    }
}
