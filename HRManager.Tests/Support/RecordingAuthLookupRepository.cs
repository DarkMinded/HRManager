using HRManager.Application.Auth;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;

namespace HRManager.Tests.Support;

internal sealed class RecordingAuthLookupRepository : IAuthLookupRepository
{
    public List<IdentityProvider> Providers { get; } =
        IdentityProviderCatalog.All.Select(name => new IdentityProvider(name)).ToList();

    public List<ConsentType> ConsentTypes { get; } =
        ConsentTypeCatalog.All.Select(name => new ConsentType(name)).ToList();

    public Task<IdentityProvider?> GetIdentityProviderAsync(
        string name,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Providers.FirstOrDefault(
            provider => string.Equals(provider.Name, name, StringComparison.Ordinal)));

    public Task<ConsentType?> GetConsentTypeAsync(
        string name,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(ConsentTypes.FirstOrDefault(
            consentType => string.Equals(consentType.Name, name, StringComparison.Ordinal)));
}
