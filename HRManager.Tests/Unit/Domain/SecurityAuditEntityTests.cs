using HRManager.Domain.Entities;

namespace HRManager.Tests.Unit.Domain;

[Trait("Category", "Unit")]
public class SecurityAuditEntityTests
{
    private static readonly DateTime UtcNow = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [Fact]
    public void LookupEntitiesNormalizeAndValidateNames()
    {
        var action = new PermissionAction(" Write ");
        Assert.Equal("Write", action.Name);
        action.ChangeName(" Read ");
        Assert.Equal("Read", action.Name);
        Assert.Throws<ArgumentException>(() => new PermissionAction(" "));
        Assert.Throws<ArgumentException>(() => action.ChangeName(" "));

        var outcome = new AuditOutcome(" Success ");
        Assert.Equal("Success", outcome.Name);
        outcome.ChangeName(" Denied ");
        Assert.Equal("Denied", outcome.Name);
        Assert.Throws<ArgumentException>(() => new AuditOutcome(" "));
        Assert.Throws<ArgumentException>(() => outcome.ChangeName(" "));
    }

    [Fact]
    public void PermissionBuildsNormalizedKeyAndValidates()
    {
        var action = new PermissionAction("Write");
        var permission = new Permission(" Positions ", action, " Create and edit ");

        Assert.Equal("positions.write", permission.Key);
        Assert.Equal("positions", permission.Resource);
        Assert.Same(action, permission.Action);
        Assert.Equal(action.Id, permission.ActionId);
        Assert.Equal("Create and edit", permission.Description);

        var read = new PermissionAction("Read");
        Assert.Throws<ArgumentException>(() => new Permission(" ", read, "description"));
        Assert.Throws<ArgumentException>(() => new Permission("positions", read, " "));
        Assert.Throws<ArgumentNullException>(() => new Permission("positions", null!, "description"));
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
        var success = new AuditOutcome("Success");
        var auditLog = new AuditLog(
            " positions.create ",
            " Position ",
            " 123 ",
            success,
            " details ",
            " user@example.com ",
            UtcNow,
            userId);

        Assert.Equal("positions.create", auditLog.Action);
        Assert.Equal("Position", auditLog.EntityType);
        Assert.Equal("123", auditLog.Target);
        Assert.Same(success, auditLog.Outcome);
        Assert.Equal(success.Id, auditLog.OutcomeId);
        Assert.Equal("details", auditLog.Details);
        Assert.Equal("user@example.com", auditLog.UserName);
        Assert.Equal(UtcNow, auditLog.CreatedAtUtc);
        Assert.Equal(userId, auditLog.CreatedById);

        var denied = new AuditOutcome("Denied");
        var minimal = new AuditLog("action", "Entity", null, denied, null, null, UtcNow, null);
        Assert.Null(minimal.Target);
        Assert.Null(minimal.Details);
        Assert.Null(minimal.UserName);
        Assert.Null(minimal.CreatedById);

        var failure = new AuditOutcome("Failure");
        Assert.Throws<ArgumentException>(() => new AuditLog(" ", "Entity", null, failure, null, null, UtcNow, null));
        Assert.Throws<ArgumentException>(() => new AuditLog("action", " ", null, failure, null, null, UtcNow, null));
        Assert.Throws<ArgumentNullException>(() => new AuditLog("action", "Entity", null, null!, null, null, UtcNow, null));
        Assert.Throws<ArgumentException>(() => new AuditLog("action", "Entity", null, failure, null, null, UtcNow.AddDays(1).ToLocalTime(), null));
    }
}
