using HRManager.Domain.Entities;

namespace HRManager.Tests.Unit.Domain;

[Trait("Category", "Unit")]
public class SecurityAuditEntityTests
{
    private static readonly DateTime UtcNow = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [Fact]
    public void PermissionBuildsNormalizedKeyAndValidates()
    {
        var permission = new Permission(" Positions ", PermissionAction.Write, " Create and edit ");

        Assert.Equal("positions.write", permission.Key);
        Assert.Equal("positions", permission.Resource);
        Assert.Equal(PermissionAction.Write, permission.Action);
        Assert.Equal("Create and edit", permission.Description);

        Assert.Throws<ArgumentException>(() => new Permission(" ", PermissionAction.Read, "description"));
        Assert.Throws<ArgumentException>(() => new Permission("positions", PermissionAction.Read, " "));
    }

    [Fact]
    public void RolePermissionRequiresIdentifiers()
    {
        var roleId = Guid.NewGuid();
        var permissionId = Guid.NewGuid();
        var rolePermission = new RolePermission(roleId, permissionId);

        Assert.Equal(roleId, rolePermission.RoleId);
        Assert.Equal(permissionId, rolePermission.PermissionId);
        Assert.Throws<ArgumentException>(() => new RolePermission(Guid.Empty, permissionId));
        Assert.Throws<ArgumentException>(() => new RolePermission(roleId, Guid.Empty));
    }

    [Fact]
    public void AuditLogNormalizesFieldsAndValidates()
    {
        var userId = Guid.NewGuid();
        var auditLog = new AuditLog(
            " positions.create ",
            " Position ",
            " 123 ",
            AuditOutcome.Success,
            " details ",
            " user@example.com ",
            UtcNow,
            userId);

        Assert.Equal("positions.create", auditLog.Action);
        Assert.Equal("Position", auditLog.EntityType);
        Assert.Equal("123", auditLog.Target);
        Assert.Equal(AuditOutcome.Success, auditLog.Outcome);
        Assert.Equal("details", auditLog.Details);
        Assert.Equal("user@example.com", auditLog.UserName);
        Assert.Equal(UtcNow, auditLog.CreatedAtUtc);
        Assert.Equal(userId, auditLog.CreatedById);

        var minimal = new AuditLog("action", "Entity", null, AuditOutcome.Denied, null, null, UtcNow, null);
        Assert.Null(minimal.Target);
        Assert.Null(minimal.Details);
        Assert.Null(minimal.UserName);
        Assert.Null(minimal.CreatedById);

        Assert.Throws<ArgumentException>(() => new AuditLog(" ", "Entity", null, AuditOutcome.Success, null, null, UtcNow, null));
        Assert.Throws<ArgumentException>(() => new AuditLog("action", " ", null, AuditOutcome.Success, null, null, UtcNow, null));
        Assert.Throws<ArgumentException>(() => new AuditLog("action", "Entity", null, AuditOutcome.Success, null, null, UtcNow.AddDays(1).ToLocalTime(), null));
    }
}
