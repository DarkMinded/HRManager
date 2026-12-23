using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class AuditLog : Entity
{
    [ExcludeFromCodeCoverage]
    private AuditLog()
    {
    }

    public AuditLog(
        string action,
        string entityType,
        string? entityId,
        AuditOutcome outcome,
        string? details,
        string? userName,
        DateTime occurredAtUtc,
        Guid? userId)
    {
        if (string.IsNullOrWhiteSpace(action))
            throw new ArgumentException("Audit action is required.", nameof(action));

        if (string.IsNullOrWhiteSpace(entityType))
            throw new ArgumentException("Audit entity type is required.", nameof(entityType));

        ArgumentNullException.ThrowIfNull(outcome);

        Action = action.Trim();
        EntityType = entityType.Trim();
        Target = string.IsNullOrWhiteSpace(entityId) ? null : entityId.Trim();
        Outcome = outcome;
        OutcomeId = outcome.Id;
        Details = string.IsNullOrWhiteSpace(details) ? null : details.Trim();
        UserName = string.IsNullOrWhiteSpace(userName) ? null : userName.Trim();
        MarkCreated(occurredAtUtc, userId);
    }

    public string Action { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty;
    public string? Target { get; private set; }
    public AuditOutcome Outcome { get; private set; } = null!;
    public Guid OutcomeId { get; private set; }
    public string? Details { get; private set; }
    public string? UserName { get; private set; }
}
