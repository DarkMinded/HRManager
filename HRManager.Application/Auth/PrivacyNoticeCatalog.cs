namespace HRManager.Application.Auth;

public sealed record PrivacyNoticeSection(string Heading, string Body);

public static class PrivacyNoticeCatalog
{
    public const string CurrentVersion = "2026-12-23";

    public static IReadOnlyList<PrivacyNoticeSection> Sections { get; } =
    [
        new(
            "Controller and purpose",
            "HRManager processes your account and employment records to provide the HR portal, authentication, and timesheet workflows."),
        new(
            "Data minimisation",
            "We store your email address, optional display name, password hash, external identity subject identifiers, consent records, roles, and the HR records you create. External providers are only used to verify identity; only the provider name and subject identifier are retained."),
        new(
            "Legal basis and consent",
            "Account registration relies on your explicit consent to this privacy notice and, where applicable, the performance of your employment relationship."),
        new(
            "Retention and your rights",
            "Records are kept only as long as required for the HR service and legal obligations. You can export your personal data or request erasure from your account privacy page; security audit entries may be retained where required by law."),
        new(
            "Security",
            "Passwords are stored as salted hashes. External sign-in is linked to your account but never replaces the requirement to set a password."),
        new(
            "Contact",
            "Contact your organisation's HR or data protection officer for access, rectification, restriction, portability, or objection requests.")
    ];
}
