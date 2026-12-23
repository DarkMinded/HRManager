using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class ExternalIdentity : Entity
{
    [ExcludeFromCodeCoverage]
    private ExternalIdentity()
    {
    }

    public ExternalIdentity(Guid userId, IdentityProvider provider, string subject)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User identifier is required.", nameof(userId));

        ArgumentNullException.ThrowIfNull(provider);

        if (string.IsNullOrWhiteSpace(subject))
            throw new ArgumentException("External identity subject is required.", nameof(subject));

        UserId = userId;
        Provider = provider;
        ProviderId = provider.Id;
        Subject = subject.Trim();
    }

    public Guid UserId { get; private set; }
    public IdentityProvider Provider { get; private set; } = null!;
    public Guid ProviderId { get; private set; }
    public string Subject { get; private set; } = string.Empty;
}
