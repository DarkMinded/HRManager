using HRManager.Application.Common;
using MediatR;

namespace HRManager.Application.Security;

public sealed record CurrentUserAccessDto(bool IsAdmin, IReadOnlyList<string> PermissionKeys)
{
    public bool Has(string permissionKey) =>
        PermissionKeys.Contains(permissionKey, StringComparer.Ordinal);

    public bool HasAny(params string[] permissionKeys) =>
        permissionKeys.Any(Has);
}

public sealed class GetCurrentUserAccessQuery : IRequest<Result<CurrentUserAccessDto>>;

public sealed class GetCurrentUserAccessHandler
    : IRequestHandler<GetCurrentUserAccessQuery, Result<CurrentUserAccessDto>>
{
    private readonly ICurrentUser _currentUser;
    private readonly IPermissionService _permissionService;

    public GetCurrentUserAccessHandler(
        ICurrentUser currentUser,
        IPermissionService permissionService)
    {
        _currentUser = currentUser;
        _permissionService = permissionService;
    }

    public async Task<Result<CurrentUserAccessDto>> Handle(
        GetCurrentUserAccessQuery request,
        CancellationToken cancellationToken)
    {
        var currentUser = await _currentUser.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            return Result.Failure<CurrentUserAccessDto>(
                new ResultError(ResultErrorType.Unauthorized, "Authentication required."));

        var permissionKeys = await _permissionService.GetPermissionsAsync(userId, cancellationToken);
        var isAdmin = await _permissionService.IsInGroupAsync(
            userId,
            PermissionCatalog.AdminRole,
            cancellationToken);
        return Result.Success(new CurrentUserAccessDto(isAdmin, permissionKeys));
    }
}
