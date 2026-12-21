using System.Diagnostics.CodeAnalysis;
namespace HRManager.Domain.Entities;

public abstract class Person : Entity
{
    public string Name { get; private set; } = string.Empty;
    public DateTime BirthDate { get; private set; }
    public string? TaxId { get; private set; }
    public string? SocialSecurityNumber { get; private set; }

    public ICollection<Contact> Contacts { get; private set; } = [];

    [ExcludeFromCodeCoverage]
    protected Person()
    {
    }

    protected Person(string name, DateTime birthDate)
    {
        ChangeName(name);
        BirthDate = NormalizeUtc(birthDate);
    }

    public void ChangeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));

        Name = name.Trim();
    }

    public void ChangeTaxId(string? taxId)
    {
        TaxId = string.IsNullOrWhiteSpace(taxId) ? null : taxId.Trim();
    }

    public void ChangeSocialSecurityNumber(string? socialSecurityNumber)
    {
        SocialSecurityNumber = string.IsNullOrWhiteSpace(socialSecurityNumber)
            ? null
            : socialSecurityNumber.Trim();
    }
}
