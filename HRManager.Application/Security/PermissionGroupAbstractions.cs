using HRManager.Application.Common;

namespace HRManager.Application.Security;

public sealed record PermissionGroupSnapshot(
    Guid GroupId,
    string Name,
    IReadOnlyList<string> PermissionKeys);

public sealed record PermissionSnapshot(
    Guid PermissionId,
    string Key,
    string Resource,
    string Action,
    string Description);

public sealed record UserGroupsSnapshot(
    Guid UserId,
    string Email,
    string? DisplayName,
    IReadOnlyList<Guid> GroupIds);

public sealed record PermissionManagementSnapshot(
    IReadOnlyList<PermissionGroupSnapshot> Groups,
    IReadOnlyList<PermissionSnapshot> Permissions,
    IReadOnlyList<UserGroupsSnapshot> Users);

public interface IPermissionGroupStore
{
    Task<PermissionManagementSnapshot> GetSnapshotAsync(
        CancellationToken cancellationToken = default);

    Task<Result> UpdateGroupPermissionsAsync(
        Guid groupId,
        IReadOnlyCollection<string> permissionKeys,
        CancellationToken cancellationToken = default);

    Task<Result> UpdateUserGroupsAsync(
        Guid userId,
        IReadOnlyCollection<Guid> groupIds,
        CancellationToken cancellationToken = default);
}
