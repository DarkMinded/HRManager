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

    public async Task<CurrentUserInfo> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext?.User.Identity?.IsAuthenticated == true)
            return CurrentUserInfo.FromPrincipal(httpContext.User);

        try
        {
            var state = await _authenticationStateProvider.GetAuthenticationStateAsync().WaitAsync(cancellationToken);
            return CurrentUserInfo.FromPrincipal(state.User);
        }
        catch (InvalidOperationException)
        {
            return CurrentUserInfo.Anonymous;
        }
    }
}
