using HRManager.Application.Common;
using HRManager.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace HRManager.Infrastructure.Identity;

public sealed class PermissionService : IPermissionService
{
    private readonly AppDbContext _context;

    public PermissionService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> HasPermissionAsync(
        Guid userId,
        string permissionKey,
        CancellationToken cancellationToken = default)
    {
        return await (
            from userRole in _context.UserRoles
            join rolePermission in _context.RolePermissions on userRole.RoleId equals rolePermission.RoleId
            join permission in _context.Permissions on rolePermission.PermissionId equals permission.Id
            where userRole.UserId == userId && permission.Key == permissionKey
            select permission.Id).AnyAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await (
            from userRole in _context.UserRoles
            join rolePermission in _context.RolePermissions on userRole.RoleId equals rolePermission.RoleId
            join permission in _context.Permissions on rolePermission.PermissionId equals permission.Id
            where userRole.UserId == userId
            select permission.Key).Distinct().ToListAsync(cancellationToken);
    }

    public async Task<bool> IsInGroupAsync(
        Guid userId,
        string groupName,
        CancellationToken cancellationToken = default)
    {
        return await (
            from userRole in _context.UserRoles
            join role in _context.Roles on userRole.RoleId equals role.Id
            where userRole.UserId == userId && role.Name == groupName
            select role.Id).AnyAsync(cancellationToken);
    }
}
