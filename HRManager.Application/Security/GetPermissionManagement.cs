using HRManager.Application.Common;
using MediatR;

namespace HRManager.Application.Security;

public sealed record GroupPermissionsDto(
    Guid GroupId,
    string Name,
    IReadOnlyList<string> PermissionKeys);

public sealed record PermissionOptionDto(
    Guid PermissionId,
    string Key,
    string Resource,
    string Action,
    string Description);

public sealed record UserGroupMembershipDto(
    Guid UserId,
    string Email,
    string? DisplayName,
    IReadOnlyList<Guid> GroupIds);

public sealed record PermissionManagementDto(
    IReadOnlyList<GroupPermissionsDto> Groups,
    IReadOnlyList<PermissionOptionDto> Permissions,
    IReadOnlyList<UserGroupMembershipDto> Users);

public sealed class GetPermissionManagementQuery
    : IRequest<Result<PermissionManagementDto>>, IRequireAdminGroup, IAuditedRequest
{
    public string AuditAction => "permissions.query";
    public string EntityType => "PermissionGroup";
}

public sealed class GetPermissionManagementHandler
    : IRequestHandler<GetPermissionManagementQuery, Result<PermissionManagementDto>>
{
    private readonly IPermissionGroupStore _store;

    public GetPermissionManagementHandler(IPermissionGroupStore store)
    {
        _store = store;
    }

    public async Task<Result<PermissionManagementDto>> Handle(
        GetPermissionManagementQuery request,
        CancellationToken cancellationToken)
    {
        var snapshot = await _store.GetSnapshotAsync(cancellationToken);
        return Result.Success(new PermissionManagementDto(
            snapshot.Groups
                .Select(group => new GroupPermissionsDto(
                    group.GroupId,
                    group.Name,
                    group.PermissionKeys))
                .ToList(),
            snapshot.Permissions
                .Select(permission => new PermissionOptionDto(
                    permission.PermissionId,
                    permission.Key,
                    permission.Resource,
                    permission.Action,
                    permission.Description))
                .ToList(),
            snapshot.Users
                .Select(user => new UserGroupMembershipDto(
                    user.UserId,
                    user.Email,
                    user.DisplayName,
                    user.GroupIds))
                .ToList()));
    }
}
