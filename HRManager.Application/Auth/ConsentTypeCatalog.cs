namespace HRManager.Application.Auth;

public static class ConsentTypeCatalog
{
    public const string PrivacyNotice = "PrivacyNotice";

    public static IReadOnlyList<string> All { get; } = [PrivacyNotice];
}
