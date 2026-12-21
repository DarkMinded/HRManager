using System.Diagnostics.CodeAnalysis;
namespace HRManager.Domain.Entities;

public class Contact : Entity
{
    [ExcludeFromCodeCoverage]
    private Contact()
    {
    }

    public Contact(ContactType contactType, string value)
    {
        ChangeContactType(contactType);
        ChangeValue(value);
    }

    public ContactType ContactType { get; private set; } = null!;
    public Guid ContactTypeId { get; private set; }
    public string Value { get; private set; } = string.Empty;
    public bool IsPrimary { get; init; }
    public Guid? EmployeeId { get; private set; }
    public Employee? Employee { get; private set; }

    public void ChangeValue(string newValue)
    {
        if (string.IsNullOrWhiteSpace(newValue))
            throw new ArgumentException("Contact value is required.", nameof(newValue));

        Value = newValue.Trim();
    }

    public void ChangeContactType(ContactType newType)
    {
        ArgumentNullException.ThrowIfNull(newType);
        ContactType = newType;
        ContactTypeId = newType.Id;
    }

    public void AssignEmployee(Employee? employee)
    {
        Employee = employee;
        EmployeeId = employee?.Id;
    }
}
