namespace HRManager.Application.Common;

public static class ApplicationStatusCatalog
{
    public const string Submitted = "Submitted";
    public const string Reviewed = "Reviewed";
    public const string Rejected = "Rejected";

    public static IReadOnlyList<string> All { get; } = [Submitted, Reviewed, Rejected];
}
