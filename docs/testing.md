# Testing

## Test layers

| Category | Tooling | Where | Command |
|----------|---------|-------|---------|
| Unit / acceptance | xUnit v3, Reqnroll, bUnit | Local | `./scripts/test.sh` |
| Integration / UI | xUnit v3, Testcontainers (PostgreSQL & SQL Server), Playwright | Dedicated test host `192.168.1.8` | `./scripts/test-remote.sh` |

Tests live in `HRManager.Tests` and use `Category` traits (`Unit`, `Integration`, `Acceptance`, `UI`).
The local loop includes unit, acceptance, bUnit component tests for `HRManager.WebUI`, and in-process API endpoint tests with fake repositories/services; Testcontainers integration and Playwright browser E2E tests run on the remote host.
The integrated suite runs against isolated Testcontainers databases; the test host has no production workloads.

## Local TDD loop

Requires a .NET 10 SDK (the script prefers `~/.dotnet/dotnet` when present).

```bash
./scripts/test.sh                               # local tests (excludes Integration and UI) + coverage
TEST_FILTER="Category=Unit" ./scripts/test.sh   # unit tests only
```

Coverage is written to `TestResults/` as Cobertura XML (`coverage.cobertura.xml`). Both test scripts run
`scripts/check-coverage.sh` automatically after a successful test run.

## Coverage gates

| Scope | Line | Branch |
|-------|------|--------|
| Domain | ≥ 95% | ≥ 90% |
| Application | ≥ 90% | ≥ 80% |
| Overall solution | ≥ 85% | ≥ 75% |
| New/changed code target | ≥ 90% | — |

Excluded from the gate: EF migrations, generated/designer files, `obj/` output, and composition roots (`Program.cs`).
The local loop enforces Domain and Application gates because integration tests are excluded there; the remote
full-suite run enforces all three gates. A committed ratchet baseline in `scripts/coverage-baseline.env` also fails
the gate if coverage drops below the last accepted values. After intentionally improving coverage, raise the
baseline from a passing run:

```bash
./scripts/check-coverage.sh
COVERAGE_SCOPE=local ./scripts/check-coverage.sh
UPDATE_COVERAGE_BASELINE=1 ./scripts/test.sh
UPDATE_COVERAGE_BASELINE=1 ./scripts/test-remote.sh
```

## Full remote suite

`scripts/test-remote.sh` syncs the source to `/tmp/hrmanager-tests` on `192.168.1.8` (test-only host;
no production workloads), builds `Dockerfile.tests` if needed (`.NET 10 SDK` + Playwright Chromium), and runs
`dotnet test` inside a container with Docker socket access and host networking so Testcontainers can launch
isolated PostgreSQL/SQL Server containers and Playwright can drive the portal. Results are copied back to
`TestResults/`.

```bash
./scripts/test-remote.sh --filter "Category=Integration"
./scripts/test-remote.sh                           # full suite with coverage
FORCE_TEST_IMAGE_BUILD=1 ./scripts/test-remote.sh  # rebuild test runner image
```

SSH defaults to `hrman@192.168.1.8` with `~/.ssh/hrmanager_deploy`; override with `SERVER`,
`SSH_USER`, `SSH_KEY`, `REMOTE_DIR`, `TEST_RESULTS_DIR`, or `TEST_IMAGE`.

## TDD rules

- No slice starts without approved `.feature` scenarios and a Definition of Ready checklist.
- Add failing acceptance/unit tests first, then the smallest implementation to green, then refactor.
- Run the full remote suite and coverage checks before considering a slice done.
- Never commit generated `bin/`, `obj/`, or `TestResults/` output.

## Conventions and future tooling

- Repository read queries follow the conventions in the README: forward `CancellationToken`, use `AsNoTracking()`
  for read-only queries, and return `IReadOnlyList<T>` from list queries.
- Shared test project settings currently live in `HRManager.Tests.csproj`; extract them to `Directory.Build.targets`
  when a second test project is added.
- Stryker.NET mutation testing is deferred until the core HR vertical slices are stable. When introduced, target
  Domain and Application, run it as a manual/nightly check rather than in the fast local loop, and keep the coverage
  gates as the merge requirement.
