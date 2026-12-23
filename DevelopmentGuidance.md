# HRManager Development Guidance

## Architecture rules

- Business logic lives in `HRManager.Application`; domain invariants live in `HRManager.Domain`.
- Infrastructure contains databases, Identity, repositories, and provider implementations.
- WebUI and API are presentation/host layers only and call MediatR in-process.
- Permissions are modeled as entity/UI object operations: `Read`, `Write`, and `Execute`.
  Unauthorized access is blocked with an explicit result (`Unauthorized`/`Forbidden`) and audited, not silently hidden.
- **Never use enums to store states or other persisted values.** Persisted states and categories live in lookup
  tables/entities referenced by foreign keys (for example `ContactType`, `HREventType`, `PermissionAction`,
  `AuditOutcome`). C# enums are allowed only for in-memory control flow that is never mapped to the database
  (for example `ResultErrorType`).
- **Every data entity must exist in the database, including authentication entities.** Users, roles, permissions,
  and role permissions are persisted entities/tables (`ApplicationUser`, `ApplicationRole`, `Permission`,
  `RolePermission`), not enums or configuration-only values.
- Roles seeded by default: `Admin`, `HR`, `Legal`, `Manager`, `Employee`, `Prospect`.
  Default role permissions are defined in `HRManager.Application/Security/PermissionCatalog.cs`.
- Basic audit logging records mutations, authorization denials, failures, and security-relevant events through `IAuditWriter`.
- PostgreSQL is the default deployment provider; SQL Server is supported through `Database:Provider=SqlServer`.
- Repository methods accept and forward `CancellationToken`. Read-only queries use `AsNoTracking()` (list queries return `IReadOnlyList<T>`); tracked lookups are reserved for commands that mutate an entity.
