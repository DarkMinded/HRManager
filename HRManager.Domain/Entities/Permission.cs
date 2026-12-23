using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Permission is a domain concept.")]
public class Permission : Entity
{
    [ExcludeFromCodeCoverage]
    private Permission()
    {
    }

    public Permission(string resource, PermissionAction action, string description)
    {
        if (string.IsNullOrWhiteSpace(resource))
            throw new ArgumentException("Permission resource is required.", nameof(resource));

        ArgumentNullException.ThrowIfNull(action);

        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Permission description is required.", nameof(description));

        Resource = resource.Trim().ToLowerInvariant();
        Action = action;
        ActionId = action.Id;
        Key = $"{Resource}.{Action.Name.ToLowerInvariant()}";
        Description = description.Trim();
    }

    public string Key { get; private set; } = string.Empty;
    public string Resource { get; private set; } = string.Empty;
    public PermissionAction Action { get; private set; } = null!;
    public Guid ActionId { get; private set; }
    public string Description { get; private set; } = string.Empty;
}
