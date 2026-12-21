using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "RolePermission is a domain concept.")]
public class RolePermission : Entity
{
    [ExcludeFromCodeCoverage]
    private RolePermission()
    {
    }

    public RolePermission(Guid roleId, Guid permissionId)
    {
        if (roleId == Guid.Empty)
            throw new ArgumentException("Role identifier is required.", nameof(roleId));

        if (permissionId == Guid.Empty)
            throw new ArgumentException("Permission identifier is required.", nameof(permissionId));

        RoleId = roleId;
        PermissionId = permissionId;
    }

    public Guid RoleId { get; private set; }
    public Guid PermissionId { get; private set; }
    public Permission Permission { get; private set; } = null!;
}
