using System.ComponentModel.DataAnnotations;

namespace HRManager.Domain.Entities;

public class Contact
{
    [Key]
    public long Id { get; set; }

    [Required]
    public required string Type { get; set; }

    [Required]
    public required string Value { get; set; }

    public bool IsPrimary { get; set; }

    public long EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
