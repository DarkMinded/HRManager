using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class PendingPasswordSetup : Entity
{
    [ExcludeFromCodeCoverage]
    private PendingPasswordSetup()
    {
    }

    public PendingPasswordSetup(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User identifier is required.", nameof(userId));

        UserId = userId;
    }

    public Guid UserId { get; private set; }
}
