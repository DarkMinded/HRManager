using System.ComponentModel.DataAnnotations;

namespace HRManager.Domain.Entities;

public class Contract
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public required string RelativePath { get; set; }
    public required string MimeType { get; set; }
    public DateTime LastSaved { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
