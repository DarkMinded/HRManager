namespace HRManager.Application.Common;

public static class AuditOutcomeCatalog
{
    public const string Success = "Success";
    public const string Denied = "Denied";
    public const string Failure = "Failure";

    public static IReadOnlyList<string> All { get; } = [Success, Denied, Failure];
}
