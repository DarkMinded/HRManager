using HRManager.Application.Common;
using Microsoft.AspNetCore.Http;

namespace HRManager.Infrastructure.Identity;

public sealed class HttpContextCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpContextCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<CurrentUserInfo> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(CurrentUserInfo.FromPrincipal(_httpContextAccessor.HttpContext?.User));
    }
}
