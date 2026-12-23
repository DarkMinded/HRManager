using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class ConsentType : Entity
{
    [ExcludeFromCodeCoverage]
    private ConsentType()
    {
    }

    public ConsentType(string name)
    {
        ChangeName(name);
    }

    public string Name { get; private set; } = string.Empty;

    public void ChangeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Consent type name is required.", nameof(name));

        Name = name.Trim();
    }
}
