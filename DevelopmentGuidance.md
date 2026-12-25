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
- Authentication and privacy entities are persisted, not configuration-only: `IdentityProvider`, `ConsentType`,
  `ExternalIdentity`, `UserConsent`, and `PendingPasswordSetup` are mapped in `AppDbContext` and seeded by
  `IdentitySeeder` (`Google`, `OpenIdConnect`, `PrivacyNotice`). Use lookup entities for provider/consent names,
  never enums.
- Registration requires explicit consent to the current versioned privacy notice (`PrivacyNoticeCatalog`), and
  every authentication/account action that mutates state or accesses personal data goes through a MediatR command
  or query in `HRManager.Application` with validation, permissions, and audit metadata.
- External identities are linked by provider and subject, or by verified email for existing accounts; linking must
  respect consent requirements. External authentication never replaces password authentication: externally registered
  users receive a pending password setup and must complete it before signing in. External provider configuration
  lives under `Authentication:Google` and `Authentication:OpenIdConnect` and is disabled when credentials are absent.
- GDPR/RGPD self-service export and erasure are exposed through `ExportMyDataQuery` (`accounts.read`) and
  `DeleteMyAccountCommand` (`accounts.execute`), audited like other operations. Every role, including `Prospect`,
  receives the `accounts.read`, `accounts.write`, and `accounts.execute` self-management permissions by default.
  Keep personal data minimised: store only the external provider name and subject identifier, not external tokens
  or profile payloads.
- PostgreSQL is the default deployment provider; SQL Server is supported through `Database:Provider=SqlServer`.
- Development and Test environments may seed one test user per profile when `Seed:TestUsers=true` and show their credentials on `/login`; Production keeps this disabled. Test accounts use the same persisted Identity users/roles as normal accounts.
- Repository methods accept and forward `CancellationToken`. Read-only queries use `AsNoTracking()` (list queries return `IReadOnlyList<T>`); tracked lookups are reserved for commands that mutate an entity.

## Versioning and compatibility

- Every `HRManager.*` project carries a `major.minor.build` version in `versioning/versions.json`;
  `versioning/versions.props` is generated from it and imported by `Directory.Build.props`.
- `compatibility` in `versioning/versions.json` maps each project to the exact versions of its direct
  project references that it is built and tested against. `HRManager.Tests` enforces that the manifest
  covers every project, matches project references, and matches assembly metadata.
- When a change affects related projects, bump those projects together with
  `./scripts/version.sh bump <project>...` (`--minor` for compatible feature changes, `--major` for
  breaking changes, default increments `build`). Commit both generated version files with the change.

## Recruitment (positions, replies, and job requests)

- Domain entities: `PositionQuestion`, `PositionApplication`, `PositionApplicationAnswer`, `PositionApplicationStatus`,
  `JobRequest`, and `JobRequestStatus`; all are mapped in `AppDbContext` and seeded lookup statuses come from
  `ApplicationStatusCatalog` and `JobRequestStatusCatalog` (no enums persisted).
- A position can have zero or more ordered reply questions (`Prompt`, `DisplayOrder`, `IsRequired`). Candidates answer
  them on the position reply form; each stored answer snapshots `QuestionPrompt` so editing questions later does not
  alter historical replies.
- Candidate CVs are parsed by `ICvParser` (`CvParser`) for PDF, DOCX, TXT, MD, and CSV files (max 5 MB) to pre-fill
  name, email, and phone. Parsed extraction reuses the `applications.write` permission.
- Managers create job requests to HR (`jobrequests.write`); HR/Admin approve or reject submitted requests
  (`jobrequests.execute`). Replies are reviewed with `applications.read` / `applications.execute`.
- All recruitment commands/queries live in `HRManager.Application/Positions`, `Recruitment`, and `JobRequests`, with
  persistence in `HRManager.Infrastructure` and UI routes in `HRManager.WebUI`.

## Portal navigation

- After sign-in the portal home (`/`) is a permission-filtered card dashboard (`Home`), not a full top navigation menu.
- `GetCurrentUserAccessQuery` returns the signed-in user's permission keys and Admin-group membership using `IPermissionService.GetPermissionsAsync` / `IsInGroupAsync`.
- Hub pages (`JobOffersHub` at `/job-offers`, `TimesheetsHub` at `/timesheets-hub`, `AdminHub` at `/admin`) render only the cards allowed by the current user's permissions; access checks remain enforced on each destination page and command handler.
