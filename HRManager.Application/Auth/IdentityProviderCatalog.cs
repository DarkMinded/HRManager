namespace HRManager.Application.Auth;

public static class IdentityProviderCatalog
{
    public const string Google = "Google";
    public const string OpenIdConnect = "OpenIdConnect";

    public static IReadOnlyList<string> All { get; } = [Google, OpenIdConnect];

    public static string? Normalize(string? providerName)
    {
        if (string.IsNullOrWhiteSpace(providerName))
            return null;

        var trimmed = providerName.Trim();
        if (string.Equals(trimmed, Google, StringComparison.OrdinalIgnoreCase))
            return Google;

        if (string.Equals(trimmed, OpenIdConnect, StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "openid", StringComparison.OrdinalIgnoreCase))
            return OpenIdConnect;

        return null;
    }
}
