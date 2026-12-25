using HRManager.Application.Security;

namespace HRManager.Infrastructure.Identity;

public sealed record TestUserDefinition(string Role, string Email, string Password, string DisplayName);

public static class TestUserCatalog
{
    public static IReadOnlyList<TestUserDefinition> Accounts { get; } =
    [
        new(PermissionCatalog.AdminRole, "test.admin@hrmanager.local", "TestAdmin123!", "Test Administrator"),
        new(PermissionCatalog.HrRole, "test.hr@hrmanager.local", "TestHr123!", "Test HR"),
        new(PermissionCatalog.LegalRole, "test.legal@hrmanager.local", "TestLegal123!", "Test Legal"),
        new(PermissionCatalog.ManagerRole, "test.manager@hrmanager.local", "TestManager123!", "Test Manager"),
        new(PermissionCatalog.EmployeeRole, "test.employee@hrmanager.local", "TestEmployee123!", "Test Employee"),
        new(PermissionCatalog.ProspectRole, "test.prospect@hrmanager.local", "TestProspect123!", "Test Prospect")
    ];
}
