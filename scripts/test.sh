#!/usr/bin/env bash
set -euo pipefail

# Fast local test loop (no Docker required).
#
# Usage:
#   ./scripts/test.sh                              # unit + acceptance tests, no integration
#   TEST_FILTER="Category=Unit" ./scripts/test.sh  # unit tests only
#   ./scripts/test.sh --filter "Category=Unit"
#
# The full integration/UI suite runs on the dedicated test host via
# ./scripts/test-remote.sh.

if [[ -z "${DOTNET:-}" ]]; then
  if [[ -x "${HOME}/.dotnet/dotnet" ]]; then
    DOTNET="${HOME}/.dotnet/dotnet"
  else
    DOTNET="dotnet"
  fi
fi

REPO_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
TEST_PROJECT="${TEST_PROJECT:-HRManager.Tests/HRManager.Tests.csproj}"
TEST_RESULTS_DIR="${TEST_RESULTS_DIR:-TestResults}"
TEST_FILTER="${TEST_FILTER:-Category!=Integration&Category!=UI}"

# Some Linux mounts (for example the ntfs3 Windows share used by the agent)
# cannot mmap testhost dependencies. Mirror the source to a native temp
# filesystem in that case while keeping incremental build output there.
RUN_DIR="${TEST_WORK_DIR:-}"
if [[ -z "${RUN_DIR}" ]]; then
  MOUNT_FS="$(findmnt -n -o FSTYPE -T "${REPO_DIR}" 2>/dev/null || stat -f -c '%T' "${REPO_DIR}" 2>/dev/null || true)"
  case "${MOUNT_FS}" in
    ntfs*|fuseblk|9p|cifs|vboxsf) RUN_DIR="${TMPDIR:-/tmp}/hrmanager-local-tests" ;;
  esac
fi

if [[ -n "${RUN_DIR}" ]]; then
  mkdir -p "${RUN_DIR}"
  rsync -a --delete \
    --exclude '.git' \
    --exclude '.vs' \
    --exclude '.idea' \
    --exclude 'bin' \
    --exclude 'obj' \
    --exclude 'HRManager.UI' \
    --exclude 'TestResults' \
    --exclude '.env' \
    "${REPO_DIR}/" "${RUN_DIR}/"
else
  RUN_DIR="${REPO_DIR}"
fi

ARGS=(
  test "${TEST_PROJECT}"
  --nologo
  --collect:"XPlat Code Coverage"
  --results-directory "${TEST_RESULTS_DIR}"
)

if [[ -n "${TEST_FILTER}" ]]; then
  ARGS+=(--filter "${TEST_FILTER}")
fi

set +e
(cd "${RUN_DIR}" && "${DOTNET}" "${ARGS[@]}" "$@")
status=$?
set -e

if [[ "${RUN_DIR}" != "${REPO_DIR}" && -d "${RUN_DIR}/${TEST_RESULTS_DIR}" ]]; then
  mkdir -p "${REPO_DIR}/${TEST_RESULTS_DIR}"
  rsync -a --delete "${RUN_DIR}/${TEST_RESULTS_DIR}/" "${REPO_DIR}/${TEST_RESULTS_DIR}/" || true
fi

if [[ "${status}" -eq 0 && "${SKIP_COVERAGE_GATE:-0}" != "1" ]]; then
  COVERAGE_SCOPE="${COVERAGE_SCOPE:-local}" "${REPO_DIR}/scripts/check-coverage.sh"
fi

exit "${status}"
