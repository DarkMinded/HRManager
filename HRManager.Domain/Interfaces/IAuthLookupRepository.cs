using HRManager.Domain.Entities;

namespace HRManager.Domain.Interfaces;

public interface IAuthLookupRepository
{
    Task<IdentityProvider?> GetIdentityProviderAsync(
        string name,
        CancellationToken cancellationToken = default);

    Task<ConsentType?> GetConsentTypeAsync(
        string name,
        CancellationToken cancellationToken = default);
}
