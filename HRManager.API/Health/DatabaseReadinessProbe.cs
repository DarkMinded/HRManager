using HRManager.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace HRManager.API.Health;

public interface IDatabaseReadinessProbe
{
    Task<bool> IsReadyAsync(CancellationToken cancellationToken = default);
}

public sealed class DatabaseReadinessProbe : IDatabaseReadinessProbe
{
    private readonly AppDbContext _context;

    public DatabaseReadinessProbe(AppDbContext context)
    {
        _context = context;
    }

    public Task<bool> IsReadyAsync(CancellationToken cancellationToken = default) =>
        _context.Database.CanConnectAsync(cancellationToken);
}
