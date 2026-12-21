using HRManager.Domain.Entities;

namespace HRManager.Application.Security;

public sealed record PermissionDefinition(
    string Key,
    string Resource,
    PermissionAction Action,
    string Description);

public static class PermissionCatalog
{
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
        new(PositionsRead, "positions", PermissionAction.Read, "View positions"),
        new(PositionsWrite, "positions", PermissionAction.Write, "Create and edit positions"),
        new(PositionsExecute, "positions", PermissionAction.Execute, "Delete and restore positions"),
        new(EmployeesRead, "employees", PermissionAction.Read, "View employee records"),
        new(EmployeesWrite, "employees", PermissionAction.Write, "Create and edit employee records")
    ];

    public static IReadOnlyList<string> DefaultPermissionsFor(string role)
    {
        return role switch
        {
            AdminRole => All.Select(permission => permission.Key).ToList(),
            HrRole => [PositionsRead, PositionsWrite, PositionsExecute, EmployeesRead, EmployeesWrite],
            LegalRole => [PositionsRead, EmployeesRead],
            ManagerRole => [PositionsRead, EmployeesRead],
            EmployeeRole => [PositionsRead],
            ProspectRole => [PositionsRead],
            _ => []
        };
    }
}
