using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class PermissionAction : Entity
{
    [ExcludeFromCodeCoverage]
    private PermissionAction()
    {
    }

    public PermissionAction(string name)
    {
        ChangeName(name);
    }

    public string Name { get; private set; } = string.Empty;

    public void ChangeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Permission action name is required.", nameof(name));

        Name = name.Trim();
    }
}
