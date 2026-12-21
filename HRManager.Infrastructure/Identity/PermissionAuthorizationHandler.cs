using HRManager.Application.Common;
using Microsoft.AspNetCore.Authorization;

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
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid userId)
            return;

        if (await _permissionService.HasPermissionAsync(userId, requirement.PermissionKey))
            context.Succeed(requirement);
    }
}
