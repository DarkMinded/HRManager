using HRManager.Application.Common;
using HRManager.Application.Security;

namespace HRManager.Tests.Support;

internal sealed class RecordingPermissionGroupStore : IPermissionGroupStore
{
    public RecordingPermissionGroupStore()
    {
        Groups = PermissionCatalog.Roles
            .Select(role => new PermissionGroupSnapshot(
                Guid.NewGuid(),
                role,
                PermissionCatalog.DefaultPermissionsFor(role).ToList()))
            .ToList();
        Permissions = PermissionCatalog.All
            .Select(definition => new PermissionSnapshot(
                Guid.NewGuid(),
                definition.Key,
                definition.Resource,
                definition.Action,
                definition.Description))
            .ToList();
    }

    public List<PermissionGroupSnapshot> Groups { get; }
    public List<PermissionSnapshot> Permissions { get; }
    public List<UserGroupsSnapshot> Users { get; } = [];
    public int SnapshotCalls { get; private set; }
    public int GroupUpdateCalls { get; private set; }
    public int UserGroupUpdateCalls { get; private set; }
    public Result? NextGroupUpdateResult { get; set; }
    public Result? NextUserGroupUpdateResult { get; set; }

    public UserGroupsSnapshot AddUser(
        string email,
        string? displayName = null,
        Guid? userId = null,
        params string[] groupNames)
    {
        var groupIds = Groups
            .Where(group => groupNames.Contains(group.Name, StringComparer.Ordinal))
            .Select(group => group.GroupId)
            .ToList();
        var user = new UserGroupsSnapshot(
            userId ?? Guid.NewGuid(),
            email,
            displayName,
            groupIds);
        Users.Add(user);
        return user;
    }

    public Guid GroupId(string groupName) =>
        Groups.Single(group => string.Equals(group.Name, groupName, StringComparison.Ordinal)).GroupId;

    public Task<PermissionManagementSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SnapshotCalls++;
        return Task.FromResult(new PermissionManagementSnapshot(
            Groups
                .Select(group => group with { PermissionKeys = group.PermissionKeys.ToList() })
                .ToList(),
            Permissions.ToList(),
            Users
                .Select(user => user with { GroupIds = user.GroupIds.ToList() })
                .ToList()));
    }

    public Task<Result> UpdateGroupPermissionsAsync(
        Guid groupId,
        IReadOnlyCollection<string> permissionKeys,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        GroupUpdateCalls++;
        if (NextGroupUpdateResult is not null)
        {
            var result = NextGroupUpdateResult;
            NextGroupUpdateResult = null;
            return Task.FromResult(result);
        }

        var index = Groups.FindIndex(group => group.GroupId == groupId);
        if (index < 0)
            return Task.FromResult(Result.NotFound("Group not found."));

        Groups[index] = Groups[index] with { PermissionKeys = permissionKeys.ToList() };
        return Task.FromResult(Result.Success());
    }

    public Task<Result> UpdateUserGroupsAsync(
        Guid userId,
        IReadOnlyCollection<Guid> groupIds,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        UserGroupUpdateCalls++;
        if (NextUserGroupUpdateResult is not null)
        {
            var result = NextUserGroupUpdateResult;
            NextUserGroupUpdateResult = null;
            return Task.FromResult(result);
        }

        var index = Users.FindIndex(user => user.UserId == userId);
        if (index < 0)
            return Task.FromResult(Result.NotFound("Account not found."));

        Users[index] = Users[index] with { GroupIds = groupIds.ToList() };
        return Task.FromResult(Result.Success());
    }
}
