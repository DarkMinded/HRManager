using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class IdentityProvider : Entity
{
    [ExcludeFromCodeCoverage]
    private IdentityProvider()
    {
    }

    public IdentityProvider(string name)
    {
        ChangeName(name);
    }

    public string Name { get; private set; } = string.Empty;

    public void ChangeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Identity provider name is required.", nameof(name));

        Name = name.Trim();
    }
}
