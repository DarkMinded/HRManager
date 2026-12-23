namespace HRManager.Application.Security;

public sealed record PermissionDefinition(
    string Key,
    string Resource,
    string Action,
    string Description);

public static class PermissionCatalog
{
    public const string ReadAction = "Read";
    public const string WriteAction = "Write";
    public const string ExecuteAction = "Execute";

    public const string AdminRole = "Admin";
    public const string HrRole = "HR";
    public const string LegalRole = "Legal";
    public const string ManagerRole = "Manager";
    public const string EmployeeRole = "Employee";
    public const string ProspectRole = "Prospect";

    public const string PositionsRead = "positions.read";
    public const string PositionsWrite = "positions.write";
    public const string PositionsExecute = "positions.execute";
    public const string EmployeesRead = "employees.read";
    public const string EmployeesWrite = "employees.write";
    public const string TimesheetsRead = "timesheets.read";
    public const string TimesheetsWrite = "timesheets.write";
    public const string TimesheetsExecute = "timesheets.execute";

    public static IReadOnlyList<string> Roles { get; } =
    [
        AdminRole,
        HrRole,
        LegalRole,
        ManagerRole,
        EmployeeRole,
        ProspectRole
    ];

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(PositionsRead, "positions", ReadAction, "View positions"),
        new(PositionsWrite, "positions", WriteAction, "Create and edit positions"),
        new(PositionsExecute, "positions", ExecuteAction, "Delete and restore positions"),
        new(EmployeesRead, "employees", ReadAction, "View employee records"),
        new(EmployeesWrite, "employees", WriteAction, "Create and edit employee records"),
        new(TimesheetsRead, "timesheets", ReadAction, "View own timesheet"),
        new(TimesheetsWrite, "timesheets", WriteAction, "Create, edit, and submit own timesheet"),
        new(TimesheetsExecute, "timesheets", ExecuteAction, "Approve or reject submitted timesheets")
    ];

    public static IReadOnlyList<string> DefaultPermissionsFor(string role)
    {
        return role switch
        {
            AdminRole => All.Select(permission => permission.Key).ToList(),
            HrRole =>
            [
                PositionsRead,
                PositionsWrite,
                PositionsExecute,
                EmployeesRead,
                EmployeesWrite,
                TimesheetsRead,
                TimesheetsWrite,
                TimesheetsExecute
            ],
            LegalRole => [PositionsRead, EmployeesRead, TimesheetsRead],
            ManagerRole => [PositionsRead, EmployeesRead, TimesheetsRead, TimesheetsExecute],
            EmployeeRole => [PositionsRead, TimesheetsRead, TimesheetsWrite],
            ProspectRole => [PositionsRead],
            _ => []
        };
    }
}
