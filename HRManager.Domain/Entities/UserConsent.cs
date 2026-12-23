using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class UserConsent : Entity
{
    [ExcludeFromCodeCoverage]
    private UserConsent()
    {
    }

    public UserConsent(Guid userId, ConsentType consentType, string privacyNoticeVersion)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User identifier is required.", nameof(userId));

        ArgumentNullException.ThrowIfNull(consentType);

        if (string.IsNullOrWhiteSpace(privacyNoticeVersion))
            throw new ArgumentException("Privacy notice version is required.", nameof(privacyNoticeVersion));

        UserId = userId;
        ConsentType = consentType;
        ConsentTypeId = consentType.Id;
        PrivacyNoticeVersion = privacyNoticeVersion.Trim();
    }

    public Guid UserId { get; private set; }
    public ConsentType ConsentType { get; private set; } = null!;
    public Guid ConsentTypeId { get; private set; }
    public string PrivacyNoticeVersion { get; private set; } = string.Empty;
}
