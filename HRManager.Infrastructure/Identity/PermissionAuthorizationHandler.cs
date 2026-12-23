using HRManager.Application.Common;
using HRManager.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace HRManager.Infrastructure.Identity;

public sealed class PermissionRequirement : IAuthorizationRequirement
{
    public PermissionRequirement(string permissionKey)
    {
        PermissionKey = permissionKey;
    }

    public string PermissionKey { get; }
}

public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly ICurrentUser _currentUser;
    private readonly IPermissionService _permissionService;

    public PermissionAuthorizationHandler(ICurrentUser currentUser, IPermissionService permissionService)
    {
        _currentUser = currentUser;
        _permissionService = permissionService;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var cancellationToken = context.Resource is HttpContext httpContext
            ? httpContext.RequestAborted
            : CancellationToken.None;
        var currentUser = await _currentUser.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            return;

        if (await _permissionService.HasPermissionAsync(userId, requirement.PermissionKey, cancellationToken))
            context.Succeed(requirement);
    }
}

public sealed class AdminGroupRequirement : IAuthorizationRequirement;

public sealed class AdminGroupAuthorizationHandler : AuthorizationHandler<AdminGroupRequirement>
{
    private readonly ICurrentUser _currentUser;
    private readonly IPermissionService _permissionService;

    public AdminGroupAuthorizationHandler(ICurrentUser currentUser, IPermissionService permissionService)
    {
        _currentUser = currentUser;
        _permissionService = permissionService;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AdminGroupRequirement requirement)
    {
        var cancellationToken = context.Resource is HttpContext httpContext
            ? httpContext.RequestAborted
            : CancellationToken.None;
        var currentUser = await _currentUser.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            return;

        if (await _permissionService.IsInGroupAsync(userId, PermissionCatalog.AdminRole, cancellationToken))
            context.Succeed(requirement);
    }
}
