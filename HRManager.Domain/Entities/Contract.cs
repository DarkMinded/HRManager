using System.Diagnostics.CodeAnalysis;
namespace HRManager.Domain.Entities;

public class Contract : Entity
{
    [ExcludeFromCodeCoverage]
    private Contract()
    {
    }

    public Contract(string relativePath, string mimeType, Guid employeeId, DateTime lastSaved)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            throw new ArgumentException("Contract path is required.", nameof(relativePath));

        if (string.IsNullOrWhiteSpace(mimeType))
            throw new ArgumentException("Contract MIME type is required.", nameof(mimeType));

        if (employeeId == Guid.Empty)
            throw new ArgumentException("Employee identifier is required.", nameof(employeeId));

        RelativePath = relativePath.Trim();
        MimeType = mimeType.Trim();
        EmployeeId = employeeId;
        LastSaved = NormalizeUtc(lastSaved);
    }

    public string RelativePath { get; private set; } = string.Empty;
    public string MimeType { get; private set; } = string.Empty;
    public DateTime LastSaved { get; private set; }

    public Guid EmployeeId { get; private set; }
    public Employee Employee { get; private set; } = null!;

    public void MarkSaved(DateTime lastSaved)
    {
        LastSaved = NormalizeUtc(lastSaved);
    }
}
