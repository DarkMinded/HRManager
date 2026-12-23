namespace HRManager.Application.Common;

public static class TimesheetStatusCatalog
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public static IReadOnlyList<string> All { get; } = [Draft, Submitted, Approved, Rejected];
}
