using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class JobRequest : Entity
{
    [ExcludeFromCodeCoverage]
    private JobRequest()
    {
    }

    public JobRequest(
        Guid requestedById,
        string title,
        string description,
        string justification,
        JobRequestStatus status)
    {
        if (requestedById == Guid.Empty)
            throw new ArgumentException("Requester identifier is required.", nameof(requestedById));

        ArgumentNullException.ThrowIfNull(status);
        ChangeTitle(title);
        ChangeDescription(description);
        ChangeJustification(justification);
        RequestedById = requestedById;
        Status = status;
        StatusId = status.Id;
    }

    public Guid RequestedById { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Justification { get; private set; } = string.Empty;
    public JobRequestStatus Status { get; private set; } = null!;
    public Guid StatusId { get; private set; }
    public Guid? ReviewedById { get; private set; }
    public DateTime? ReviewedAtUtc { get; private set; }

    public void ChangeTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Job request title is required.", nameof(title));

        Title = title.Trim();
    }

    public void ChangeDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Job request description is required.", nameof(description));

        Description = description.Trim();
    }

    public void ChangeJustification(string justification)
    {
        if (string.IsNullOrWhiteSpace(justification))
            throw new ArgumentException("Job request justification is required.", nameof(justification));

        Justification = justification.Trim();
    }

    public void ChangeStatus(JobRequestStatus status, Guid reviewedById, DateTime reviewedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(status);
        if (reviewedById == Guid.Empty)
            throw new ArgumentException("Reviewer identifier is required.", nameof(reviewedById));

        Status = status;
        StatusId = status.Id;
        ReviewedById = reviewedById;
        ReviewedAtUtc = NormalizeUtc(reviewedAtUtc);
    }
}
