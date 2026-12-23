using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Infrastructure.Context;
using HRManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HRManager.Infrastructure.Repositories;

public sealed class PermissionGroupStore : IPermissionGroupStore
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PermissionGroupStore(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<PermissionManagementSnapshot> GetSnapshotAsync(
        CancellationToken cancellationToken = default)
    {
        var permissions = await _context.Permissions
            .AsNoTracking()
            .Include(permission => permission.Action)
            .OrderBy(permission => permission.Resource)
            .ThenBy(permission => permission.Key)
            .Select(permission => new PermissionSnapshot(
                permission.Id,
                permission.Key,
                permission.Resource,
                permission.Action.Name,
                permission.Description))
            .ToListAsync(cancellationToken);

        var roles = await _context.Roles
            .AsNoTracking()
            .OrderBy(role => role.Name)
            .Select(role => new { role.Id, role.Name })
            .ToListAsync(cancellationToken);

        var rolePermissions = await (
                from rolePermission in _context.RolePermissions.AsNoTracking()
                join permission in _context.Permissions.AsNoTracking()
                    on rolePermission.PermissionId equals permission.Id
                select new { rolePermission.RoleId, permission.Key })
            .ToListAsync(cancellationToken);

        var groups = roles
            .Select(role => new PermissionGroupSnapshot(
                role.Id,
                role.Name!,
                rolePermissions
                    .Where(item => item.RoleId == role.Id)
                    .Select(item => item.Key)
                    .OrderBy(key => key, StringComparer.Ordinal)
                    .ToList()))
            .ToList();

        var users = await _context.Users
            .AsNoTracking()
            .OrderBy(user => user.Email)
            .Select(user => new
            {
                user.Id,
                Email = user.Email ?? user.UserName ?? string.Empty,
                user.DisplayName
            })
            .ToListAsync(cancellationToken);
        var userRoles = await _context.UserRoles
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var userSnapshots = users
            .Select(user => new UserGroupsSnapshot(
                user.Id,
                user.Email,
                user.DisplayName,
                userRoles
                    .Where(userRole => userRole.UserId == user.Id)
                    .Select(userRole => userRole.RoleId)
                    .ToList()))
            .ToList();

        return new PermissionManagementSnapshot(groups, permissions, userSnapshots);
    }

    public async Task<Result> UpdateGroupPermissionsAsync(
        Guid groupId,
        IReadOnlyCollection<string> permissionKeys,
        CancellationToken cancellationToken = default)
    {
        if (!await _context.Roles.AnyAsync(role => role.Id == groupId, cancellationToken))
            return Result.NotFound("Group not found.");

        var requestedKeys = permissionKeys.Distinct(StringComparer.Ordinal).ToList();
        var permissionIdsByKey = await _context.Permissions
            .Where(permission => requestedKeys.Contains(permission.Key))
            .ToDictionaryAsync(
                permission => permission.Key,
                permission => permission.Id,
                StringComparer.Ordinal,
                cancellationToken);
        var missing = requestedKeys
            .Where(key => !permissionIdsByKey.ContainsKey(key))
            .ToList();
        if (missing.Count > 0)
        {
            return Result.ValidationFailure(
                missing.Select(key => $"Permission '{key}' was not found."));
        }

        var desiredPermissionIds = permissionIdsByKey.Values.ToHashSet();
        var existing = await _context.RolePermissions
            .IgnoreQueryFilters()
            .Where(rolePermission => rolePermission.RoleId == groupId)
            .ToListAsync(cancellationToken);

        foreach (var rolePermission in existing)
        {
            var isDesired = desiredPermissionIds.Contains(rolePermission.PermissionId);
            if (isDesired && rolePermission.IsDeleted)
                rolePermission.Restore(DateTime.UtcNow);
            else if (!isDesired && !rolePermission.IsDeleted)
                _context.RolePermissions.Remove(rolePermission);
        }

        var existingPermissionIds = existing
            .Select(rolePermission => rolePermission.PermissionId)
            .ToHashSet();
        foreach (var permissionId in desiredPermissionIds.Where(id => !existingPermissionIds.Contains(id)))
        {
            await _context.RolePermissions.AddAsync(
                new RolePermission(groupId, permissionId),
                cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> UpdateUserGroupsAsync(
        Guid userId,
        IReadOnlyCollection<Guid> groupIds,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result.NotFound("Account not found.");

        var requestedGroupIds = groupIds.Distinct().ToList();
        var desiredRoleNames = await _context.Roles
            .AsNoTracking()
            .Where(role => requestedGroupIds.Contains(role.Id))
            .Select(role => role.Name!)
            .ToListAsync(cancellationToken);
        if (desiredRoleNames.Count != requestedGroupIds.Count)
            return Result.ValidationFailure(["One or more groups were not found."]);

        var currentRoleNames = await _userManager.GetRolesAsync(user);
        foreach (var removedRole in currentRoleNames
                     .Except(desiredRoleNames, StringComparer.OrdinalIgnoreCase)
                     .ToList())
        {
            EnsureSucceeded(
                await _userManager.RemoveFromRoleAsync(user, removedRole),
                $"remove group '{removedRole}'");
        }

        foreach (var addedRole in desiredRoleNames
                     .Except(currentRoleNames, StringComparer.OrdinalIgnoreCase)
                     .ToList())
        {
            EnsureSucceeded(
                await _userManager.AddToRoleAsync(user, addedRole),
                $"add group '{addedRole}'");
        }

        return Result.Success();
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (result.Succeeded)
            return;

        var errors = string.Join("; ", result.Errors.Select(error => error.Description));
        throw new InvalidOperationException($"Failed to {operation}: {errors}");
    }
}
