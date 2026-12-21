namespace HRManager.Domain.Entities;

public enum PermissionAction
{
    Read,
    Write,
    Execute
}

public enum AuditOutcome
{
    Success,
    Denied,
    Failure
}
