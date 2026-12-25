# HRManager

Browser-based HR portal and REST API built with .NET 10, Blazor Web App (Interactive Server), CQRS-lite with MediatR, ASP.NET Core Identity, and Entity Framework Core on PostgreSQL or Microsoft SQL Server.

## Solution layout

| Project | Responsibility |
|---------|----------------|
| `HRManager.Domain` | Entities, domain invariants, soft-delete/audit fields, repository interfaces. No infrastructure concerns. |
| `HRManager.Application` | MediatR requests/handlers, validation, authorization, auditing behaviors, Result/error types, permission catalog. |
| `HRManager.Infrastructure` | Shared `AppDbContext`, Identity stores, repositories, permission service, audit writer, seeding, provider selection. |
| `HRManager.Infrastructure.Postgres` | PostgreSQL EF Core migrations (`InitialCreate`, `AddPersistedLookups`, `AddTimesheets`, `AddAuthAccounts`). |
| `HRManager.Infrastructure.SqlServer` | SQL Server EF Core migrations (`InitialCreate`, `AddPersistedLookups`, `AddTimesheets`, `AddAuthAccounts`). |
| `HRManager.WebUI` | Blazor Web App Interactive Server portal (local and external sign-in/registration, privacy and account data pages, Positions, recruitment/job requests, and Timesheet pages). |
| `HRManager.API` | Minimal API REST host for external clients and future MAUI clients. |
| `HRManager.UI` | Existing .NET MAUI client (future portal companion). |
| `HRManager.Tests` | xUnit v3 unit tests, Reqnroll acceptance tests, bUnit component tests, Testcontainers integration tests. |

All entity IDs and foreign keys are `Guid`/`Guid?`. Every domain entity inherits `Entity` with `IsDeleted`, UTC audit fields (`CreatedAtUtc`, `CreatedById`, `UpdatedAtUtc`, `UpdatedById`), and soft-delete/restore operations. `AppDbContext` applies soft-delete query filters and audit stamping on save.

## Development guidance

Architecture rules and development conventions are documented in [`DevelopmentGuidance.md`](DevelopmentGuidance.md).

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

Set `ApplyMigrationsOnStartup=true` together with `Seed__AdminEmail` / `Seed__AdminPassword` to apply provider migrations and seed lookup rows, roles, permissions, and an initial admin account. Seeding is idempotent, and lookup rows are seeded as persisted entities rather than enums, including identity providers (`Google`, `OpenIdConnect`) and consent types (`PrivacyNotice`).

## Authentication and privacy (GDPR/RGPD)

- Local registration and login are handled in-process through MediatR (`RegisterAccountCommand`, `LoginCommand`) and ASP.NET Core Identity cookies. New registrations receive the `Prospect` role and must explicitly accept the versioned privacy notice (`PrivacyNoticeCatalog.CurrentVersion`).
- External sign-in is available for Google (`Authentication:Google:ClientId`, `Authentication:Google:ClientSecret`) and generic OpenID Connect (`Authentication:OpenIdConnect:Authority`, `ClientId`, `ClientSecret`). Configure these via environment variables such as `Authentication__Google__ClientId`; unconfigured providers redirect back with an explicit error. External identities link by provider and subject, or by verified email when an account already exists. External registration always creates a pending mandatory password setup; users cannot sign in until they set a password through the one-time token link.
- Consent records, external identity links, and pending password setups are persisted entities (`UserConsents`, `ExternalIdentities`, `PendingPasswordSetups`) with lookup tables (`ConsentTypes`, `IdentityProviders`). The privacy notice is rendered at `/privacy`.
- Signed-in users with `accounts.read` can export their personal data as JSON from `/account/privacy`; `accounts.execute` allows self-service erasure. Both actions are permission-checked and audited, and default role permissions include account self-management for all roles including `Prospect`.
- Registration and external sign-in do not rely on external identity alone; the password setup step is mandatory before access is granted.

## Test accounts

The anonymous `/` landing page introduces the fictitious demo company Meridian People and links
its sign-in button to `/login`. In `Development` and `Test` environments (`Seed:TestUsers=true` in the matching `appsettings.*.json`),
the API seeds one account per profile and the portal lists their credentials on the `/login` front page.
Set `Seed:TestUsers=false` (or keep the default `Production` environment) to disable both seeding and the
credentials panel.

| Profile | Email | Password |
|---------|-------|----------|
| Admin | `test.admin@hrmanager.local` | `TestAdmin123!` |
| HR | `test.hr@hrmanager.local` | `TestHr123!` |
| Legal | `test.legal@hrmanager.local` | `TestLegal123!` |
| Manager | `test.manager@hrmanager.local` | `TestManager123!` |
| Employee | `test.employee@hrmanager.local` | `TestEmployee123!` |
| Prospect | `test.prospect@hrmanager.local` | `TestProspect123!` |

## Portal dashboard

After sign-in the portal lands on `/` and shows card-based navigation filtered by the signed-in user's permissions and groups:

- **Job offers** (`/job-offers`): positions, new/deleted positions, job requests, and candidate replies cards as permitted.
- **Timesheets** (`/timesheets-hub`): my timesheet and review timesheets cards as permitted.
- **Admin stuff** (`/admin`): admin-group-only cards, currently permission management.

Each card opens its page, and the hub pages show only the options allowed for that user. Cards are colour-coded per option, and each destination page uses the same colour as the card that opened it.

## Positions, replies, and job requests

- **Position replies:** authenticated users with `applications.write` can apply from a position's **Apply** link (`/positions/{id}/apply`). HR/Admin/Manager with `applications.read` can review replies at `/applications`; `applications.execute` allows marking replies reviewed or rejected.
- **CV import:** the reply form accepts PDF, DOCX, TXT, MD, and CSV CV files (up to 5 MB), extracts candidate name, email, and phone, and pre-fills the reply for review. Extracted CV text and parsed data are stored with the reply.
- **Customizable quiz:** HR/Admin with `positions.write` configure any number of required or optional questions per position on the position edit page. Answers are snapshotted with the reply, so later question edits do not rewrite historical replies.
- **Job requests:** Managers with `jobrequests.write` create job requests to HR at `/job-requests/new`. HR/Admin with `jobrequests.read` and `jobrequests.execute` review and approve or reject them at `/job-requests`.
- New default permissions: `jobrequests.read`, `jobrequests.write`, `jobrequests.execute`, `applications.read`, `applications.write`, and `applications.execute`. Managers receive job-request read/write and application read/write; HR receives full job-request/application access; every role can submit a reply (`applications.write`).

## Project versions and compatibility

Each `HRManager.*` project is versioned as `major.minor.build` in
[`versioning/versions.json`](versioning/versions.json), which also records the exact compatible
versions of its directly referenced projects. Assembly metadata is generated from
[`versioning/versions.props`](versioning/versions.props).

```bash
./scripts/version.sh show
./scripts/version.sh bump HRManager.Domain HRManager.Application
./scripts/version.sh check
```

See [`versioning/README.md`](versioning/README.md) for the workflow.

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
- Keep secrets out of source control: never commit `.env`, generate strong values for `POSTGRES_PASSWORD` and `SEED_ADMIN_PASSWORD`, restrict `.env` permissions (`chmod 600`), and prefer a secrets manager for production credentials.
- Startup seeds a default administrator account (`admin@hrmanager.local` / `Admin123!`, display name `Administrator`) when `SEED_ADMIN_EMAIL` or `SEED_ADMIN_PASSWORD` is blank. Override `SEED_ADMIN_EMAIL`, `SEED_ADMIN_PASSWORD`, and `SEED_ADMIN_DISPLAY_NAME` for any shared or production deployment, and change the password after first sign-in.
- Permission management is restricted to the `Admin` group. Groups are permission templates; users inherit the union of permissions from all groups they belong to.
- Terminate TLS at a reverse proxy in front of the portal/API and expose only the required HTTP ports.
- Deploy with `SERVER=<production-host> SSH_USER=<user> ./scripts/deploy.sh`. The script syncs the source (excluding `.git`, build output, `TestResults/`, `.env`, and the MAUI app), builds the compose stack, and waits for the API readiness endpoint `/health/ready`.

## Testing and coverage

See [`docs/testing.md`](docs/testing.md). Coverage gates are enforced by `scripts/check-coverage.sh`:

- Domain: line ≥ 95%, branch ≥ 90%
- Application: line ≥ 90%, branch ≥ 80%
- Overall solution: line ≥ 85%, branch ≥ 75%

Migrations, generated/designer files, build output, and composition roots (`Program.cs`) are excluded from the gate.
