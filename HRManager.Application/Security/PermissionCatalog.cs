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
    public const string AdminGroupPolicy = "admin.group";

    public const string PositionsRead = "positions.read";
    public const string PositionsWrite = "positions.write";
    public const string PositionsExecute = "positions.execute";
    public const string EmployeesRead = "employees.read";
    public const string EmployeesWrite = "employees.write";
    public const string TimesheetsRead = "timesheets.read";
    public const string TimesheetsWrite = "timesheets.write";
    public const string TimesheetsExecute = "timesheets.execute";
    public const string AccountsRead = "accounts.read";
    public const string AccountsWrite = "accounts.write";
    public const string AccountsExecute = "accounts.execute";
    public const string RolesRead = "roles.read";
    public const string RolesWrite = "roles.write";
    public const string RolesExecute = "roles.execute";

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
        new(TimesheetsExecute, "timesheets", ExecuteAction, "Approve or reject submitted timesheets"),
        new(AccountsRead, "accounts", ReadAction, "View and export own account data"),
        new(AccountsWrite, "accounts", WriteAction, "Update own account profile and linked identities"),
        new(AccountsExecute, "accounts", ExecuteAction, "Erase own account and personal data"),
        new(RolesRead, "roles", ReadAction, "View roles"),
        new(RolesWrite, "roles", WriteAction, "Create and edit roles"),
        new(RolesExecute, "roles", ExecuteAction, "Delete and restore roles")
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
                TimesheetsExecute,
                AccountsRead,
                AccountsWrite,
                AccountsExecute,
                RolesRead
            ],
            LegalRole =>
            [
                PositionsRead,
                EmployeesRead,
                TimesheetsRead,
                AccountsRead,
                AccountsWrite,
                AccountsExecute
            ],
            ManagerRole =>
            [
                PositionsRead,
                EmployeesRead,
                TimesheetsRead,
                TimesheetsExecute,
                AccountsRead,
                AccountsWrite,
                AccountsExecute
            ],
            EmployeeRole =>
            [
                PositionsRead,
                TimesheetsRead,
                TimesheetsWrite,
                AccountsRead,
                AccountsWrite,
                AccountsExecute
            ],
            ProspectRole =>
            [
                PositionsRead,
                AccountsRead,
                AccountsWrite,
                AccountsExecute
            ],
            _ => []
        };
    }
}
