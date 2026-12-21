using HRManager.Application.Common;
using HRManager.Domain.Entities;
using HRManager.Infrastructure.Context;

namespace HRManager.Infrastructure.Identity;

public sealed class AuditWriter : IAuditWriter
{
    private readonly AppDbContext _context;

    public AuditWriter(AppDbContext context)
    {
        _context = context;
    }

    public async Task WriteAsync(AuditLogEntry entry, CancellationToken cancellationToken = default)
    {
        var auditLog = new AuditLog(
            entry.Action,
            entry.EntityType,
            entry.EntityId,
            entry.Outcome,
            entry.Details,
            entry.UserName,
            entry.OccurredAtUtc,
            entry.UserId);

        await _context.AuditLogs.AddAsync(auditLog, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
