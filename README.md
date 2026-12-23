# HRManager

Browser-based HR portal and REST API built with .NET 10, Blazor Web App (Interactive Server), CQRS-lite with MediatR, ASP.NET Core Identity, and Entity Framework Core on PostgreSQL or Microsoft SQL Server.

## Solution layout

| Project | Responsibility |
|---------|----------------|
| `HRManager.Domain` | Entities, domain invariants, soft-delete/audit fields, repository interfaces. No infrastructure concerns. |
| `HRManager.Application` | MediatR requests/handlers, validation, authorization, auditing behaviors, Result/error types, permission catalog. |
| `HRManager.Infrastructure` | Shared `AppDbContext`, Identity stores, repositories, permission service, audit writer, seeding, provider selection. |
| `HRManager.Infrastructure.Postgres` | PostgreSQL EF Core migrations (`InitialCreate`, `AddPersistedLookups`). |
| `HRManager.Infrastructure.SqlServer` | SQL Server EF Core migrations (`InitialCreate`, `AddPersistedLookups`). |
| `HRManager.WebUI` | Blazor Web App Interactive Server portal (cookie login/logout, permission policies, Positions pages). |
| `HRManager.API` | Minimal API REST host for external clients and future MAUI clients. |
| `HRManager.UI` | Existing .NET MAUI client (future portal companion). |
| `HRManager.Tests` | xUnit v3 unit tests, Reqnroll acceptance tests, bUnit component tests, Testcontainers integration tests. |

All entity IDs and foreign keys are `Guid`/`Guid?`. Every domain entity inherits `Entity` with `IsDeleted`, UTC audit fields (`CreatedAtUtc`, `CreatedById`, `UpdatedAtUtc`, `UpdatedById`), and soft-delete/restore operations. `AppDbContext` applies soft-delete query filters and audit stamping on save.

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

## Local development

Requires the .NET 10 SDK (see `global.json`). Docker is only required for provider integration tests and container deployment.

```bash
# Run the fast unit/acceptance/component test loop (no Docker) with coverage gate
./scripts/test.sh

# Run the full integration suite (Testcontainers PostgreSQL + SQL Server) on the dedicated test host
./scripts/test-remote.sh
```

Run the portal locally (PostgreSQL connection string in `HRManager.WebUI/appsettings.Development.json` or environment variables):

```bash
dotnet run --project HRManager.WebUI
```

Run the REST API locally:

```bash
dotnet run --project HRManager.API
```

Set `ApplyMigrationsOnStartup=true` together with `Seed__AdminEmail` / `Seed__AdminPassword` to apply provider migrations and seed lookup rows, roles, permissions, and an initial admin account. Seeding is idempotent, and lookup rows are seeded as persisted entities rather than enums.

## Build notes

Package versions for all non-MAUI projects are managed centrally in `Directory.Packages.props`, with transitive
pinning enabled so security overrides such as `Microsoft.Extensions.Validation` apply without direct project
references. `HRManager.UI` opts out because its MAUI package versions are coupled to the installed workload.

This repository uses Git's SHA-256 object format. The .NET 10 SDK's bundled SourceLink targets expect 40-character
SHA-1 revision IDs, so `Directory.Build.props` temporarily disables SourceLink and source-control manager queries.
PDBs therefore do not include SourceLink metadata. If release symbols need source mapping before the SDK supports
SHA-256 repositories, either embed sources in the PDB (`<DebugType>embedded</DebugType>` or
`<EmbedAllSources>true</EmbedAllSources>`) or publish from a SHA-1 mirror clone; do not re-enable SourceLink against
this repository until the SDK handles 64-character commit IDs.

## Provider selection and migrations

`Database:Provider` accepts `Postgres` (default) or `SqlServer`. The connection string is read from `ConnectionStrings:DefaultConnection`.

Provider-specific migrations live in the matching migrations assembly; `AddInfrastructure` configures EF Core to use the right assembly. To regenerate migrations after model changes:

```bash
dotnet ef migrations add <Name> --project HRManager.Infrastructure.Postgres --startup-project HRManager.API --context AppDbContext -- --Database:Provider=Postgres
dotnet ef migrations add <Name> --project HRManager.Infrastructure.SqlServer --startup-project HRManager.API --context AppDbContext -- --Database:Provider=SqlServer
```

## Docker

```bash
cp .env.example .env   # adjust POSTGRES_PASSWORD and seed admin credentials
docker compose up --build
```

The compose stack starts PostgreSQL, the REST API on `API_PORT` (default `8080`), and the Blazor portal on `WEBUI_PORT` (default `8081`). The API applies migrations and seeds Identity/permissions on startup; the portal uses the same database. PostgreSQL is published on `POSTGRES_BIND_IP:POSTGRES_PORT` (default `127.0.0.1:5432`, localhost only); on a trusted test host set `POSTGRES_BIND_IP` to its LAN address and a free `POSTGRES_PORT` to allow local-network connections.

### Production deployment

- `192.168.1.8` is the dedicated test host for Testcontainers and Playwright; do **not** deploy production containers there, and `scripts/deploy.sh` refuses it as a target.
- Set `ASPNETCORE_ENVIRONMENT=Production` (the default in `.env.example` and `docker-compose.yml`). Do not use `Development` or `Test` for production.
- Keep secrets out of source control: never commit `.env`, generate strong values for `POSTGRES_PASSWORD` and the optional `SEED_ADMIN_PASSWORD`, restrict `.env` permissions (`chmod 600`), and prefer a secrets manager for production credentials.
- Leave `SEED_ADMIN_EMAIL` blank to skip admin seeding, or use a unique strong password and change/remove the seeded credentials after first startup.
- Terminate TLS at a reverse proxy in front of the portal/API and expose only the required HTTP ports.
- Deploy with `SERVER=<production-host> SSH_USER=<user> ./scripts/deploy.sh`. The script syncs the source (excluding `.git`, build output, `TestResults/`, `.env`, and the MAUI app), builds the compose stack, and waits for the API readiness endpoint `/health/ready`.

## Testing and coverage

See [`docs/testing.md`](docs/testing.md). Coverage gates are enforced by `scripts/check-coverage.sh`:

- Domain: line ≥ 95%, branch ≥ 90%
- Application: line ≥ 90%, branch ≥ 80%
- Overall solution: line ≥ 85%, branch ≥ 75%

Migrations, generated/designer files, build output, and composition roots (`Program.cs`) are excluded from the gate.
