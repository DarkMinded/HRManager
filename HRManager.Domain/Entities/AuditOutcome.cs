using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class AuditOutcome : Entity
{
    [ExcludeFromCodeCoverage]
    private AuditOutcome()
    {
    }

    public AuditOutcome(string name)
    {
        ChangeName(name);
    }

    public string Name { get; private set; } = string.Empty;

    public void ChangeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Audit outcome name is required.", nameof(name));

        Name = name.Trim();
    }
}
