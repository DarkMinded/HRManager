# Testing

## Test layers

| Category | Tooling | Where | Command |
|----------|---------|-------|---------|
| Unit / acceptance | xUnit v3, Reqnroll, bUnit | Local | `./scripts/test.sh` |
| Integration / UI | xUnit v3, Testcontainers (PostgreSQL & SQL Server), Playwright | Dedicated test host `192.168.1.8` | `./scripts/test-remote.sh` |

Tests live in `HRManager.Tests` and use `Category` traits (`Unit`, `Integration`, `Acceptance`, `UI`).
The integrated suite runs against isolated Testcontainers databases; the test host has no production workloads.

## Local TDD loop

Requires a .NET 10 SDK (the script prefers `~/.dotnet/dotnet` when present).

```bash
./scripts/test.sh                               # non-integration tests + coverage
TEST_FILTER="Category=Unit" ./scripts/test.sh   # unit tests only
```

Coverage is written to `TestResults/` as Cobertura XML (`coverage.cobertura.xml`).

## Full remote suite

`scripts/test-remote.sh` syncs the source to `/tmp/hrmanager-tests` on `192.168.1.8`, builds
`Dockerfile.tests` if needed (`.NET 10 SDK` + Playwright Chromium), and runs `dotnet test` inside a
container with Docker socket access and host networking so Testcontainers can launch isolated
PostgreSQL/SQL Server containers. Results are copied back to `TestResults/`.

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
