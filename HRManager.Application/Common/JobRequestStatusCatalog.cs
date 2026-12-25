namespace HRManager.Application.Common;

public static class JobRequestStatusCatalog
{
    public const string Submitted = "Submitted";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public static IReadOnlyList<string> All { get; } = [Submitted, Approved, Rejected];
}
