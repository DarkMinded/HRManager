using System.ComponentModel.DataAnnotations;

namespace HRManager.Domain.Entities;

public class Contact
{

    private Contact() { }

    public Contact(ContactType contactType, string value)
    {
        Value = value;
        ContactType = contactType;
        Id = Guid.NewGuid();
    }
    [Key]
    public Guid Id { get; init; }

    [Required]
    public required ContactType ContactType { get; set; }


    [Required]
    public string Value { get; private set; }

    public bool IsPrimary { get; init; }

    public Guid? EmployeeId { get; init; }
    public Employee? Employee { get; init; } = null!;

    public bool ChangeValue(string newValue)
    {
        Value = newValue;
        return true;
    }
    public bool ChangeContactType(ContactType newType)
    {
        ContactType = newType;
        return true;
    }
}
