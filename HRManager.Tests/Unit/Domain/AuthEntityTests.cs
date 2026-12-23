using HRManager.Domain.Entities;

namespace HRManager.Tests.Unit.Domain;

[Trait("Category", "Unit")]
public class AuthEntityTests
{
    [Fact]
    public void LookupEntitiesRequireAndTrimNames()
    {
        var provider = new IdentityProvider(" Google ");
        Assert.Equal("Google", provider.Name);
        provider.ChangeName("OpenIdConnect");
        Assert.Equal("OpenIdConnect", provider.Name);
        Assert.Throws<ArgumentException>(() => new IdentityProvider(" "));
        Assert.Throws<ArgumentException>(() => provider.ChangeName(" "));

        var consentType = new ConsentType(" PrivacyNotice ");
        Assert.Equal("PrivacyNotice", consentType.Name);
        consentType.ChangeName("Marketing");
        Assert.Equal("Marketing", consentType.Name);
        Assert.Throws<ArgumentException>(() => new ConsentType(""));
        Assert.Throws<ArgumentException>(() => consentType.ChangeName(" "));
    }

    [Fact]
    public void ExternalIdentityRequiresUserProviderAndSubject()
    {
        var provider = new IdentityProvider("Google");
        var identity = new ExternalIdentity(Guid.NewGuid(), provider, " subject ");
        Assert.Equal("subject", identity.Subject);
        Assert.Equal(provider.Id, identity.ProviderId);
        Assert.Equal(provider, identity.Provider);

        Assert.Throws<ArgumentException>(() => new ExternalIdentity(Guid.Empty, provider, "subject"));
        Assert.Throws<ArgumentNullException>(() => new ExternalIdentity(Guid.NewGuid(), null!, "subject"));
        Assert.Throws<ArgumentException>(() => new ExternalIdentity(Guid.NewGuid(), provider, " "));
    }

    [Fact]
    public void UserConsentRequiresUserTypeAndVersion()
    {
        var consentType = new ConsentType("PrivacyNotice");
        var userId = Guid.NewGuid();
        var consent = new UserConsent(userId, consentType, " 2026-12-23 ");
        Assert.Equal(userId, consent.UserId);
        Assert.Equal(consentType.Id, consent.ConsentTypeId);
        Assert.Equal(consentType, consent.ConsentType);
        Assert.Equal("2026-12-23", consent.PrivacyNoticeVersion);

        Assert.Throws<ArgumentException>(() => new UserConsent(Guid.Empty, consentType, "2026-12-23"));
        Assert.Throws<ArgumentNullException>(() => new UserConsent(userId, null!, "2026-12-23"));
        Assert.Throws<ArgumentException>(() => new UserConsent(userId, consentType, " "));
    }

    [Fact]
    public void PendingPasswordSetupRequiresUser()
    {
        var userId = Guid.NewGuid();
        Assert.Equal(userId, new PendingPasswordSetup(userId).UserId);
        Assert.Throws<ArgumentException>(() => new PendingPasswordSetup(Guid.Empty));
    }
}
