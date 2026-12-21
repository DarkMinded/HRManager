#!/usr/bin/env bash
set -euo pipefail

# Run the HRManager test suite on the dedicated test host (192.168.1.8).
#
# Usage:
#   ./scripts/test-remote.sh                          # full suite with coverage
#   ./scripts/test-remote.sh --filter "Category=Unit"
#
# Optional environment variables:
#   SERVER=192.168.1.8
#   SSH_USER=hrman
#   SSH_KEY=$HOME/.ssh/hrmanager_deploy
#   REMOTE_DIR=/tmp/hrmanager-tests
#   TEST_RESULTS_DIR=TestResults
#   TEST_IMAGE=hrmanager-test-runner:1.66.1
#   FORCE_TEST_IMAGE_BUILD=1

SERVER="${SERVER:-192.168.1.8}"
SSH_USER="${SSH_USER:-hrman}"
SSH_KEY="${SSH_KEY:-$HOME/.ssh/hrmanager_deploy}"
REMOTE_DIR="${REMOTE_DIR:-/tmp/hrmanager-tests}"
TEST_PROJECT="${TEST_PROJECT:-HRManager.Tests/HRManager.Tests.csproj}"
TEST_RESULTS_DIR="${TEST_RESULTS_DIR:-TestResults}"
TEST_IMAGE="${TEST_IMAGE:-hrmanager-test-runner:1.66.1}"
FORCE_TEST_IMAGE_BUILD="${FORCE_TEST_IMAGE_BUILD:-0}"

SSH_OPTS=(-o BatchMode=yes -o ConnectTimeout=10)
[[ -n "${SSH_KEY}" ]] && SSH_OPTS+=(-i "${SSH_KEY}")

remote() {
  ssh "${SSH_OPTS[@]}" "${SSH_USER}@${SERVER}" "$@"
}

shell_quote() {
  printf "'%s'" "${1//\'/\'\\\'\'}"
}

echo "==> Preparing ${REMOTE_DIR} on ${SERVER}"
remote "sudo rm -rf '${REMOTE_DIR}' && mkdir -p '${REMOTE_DIR}' && sudo chown \$(id -u):\$(id -g) '${REMOTE_DIR}'"

echo "==> Syncing source"
rsync -az --delete \
  -e "ssh ${SSH_OPTS[*]}" \
  --exclude '.git' \
  --exclude '.vs' \
  --exclude '.idea' \
  --exclude 'bin' \
  --exclude 'obj' \
  --exclude 'HRManager.UI' \
  --exclude 'TestResults' \
  --exclude '.env' \
  ./ "${SSH_USER}@${SERVER}:${REMOTE_DIR}/"

echo "==> Ensuring test runner image ${TEST_IMAGE}"
if [[ "${FORCE_TEST_IMAGE_BUILD}" == "1" ]]; then
  remote "cd '${REMOTE_DIR}' && docker build --no-cache -f Dockerfile.tests -t '${TEST_IMAGE}' ."
else
  remote "cd '${REMOTE_DIR}' && if ! docker image inspect '${TEST_IMAGE}' >/dev/null 2>&1; then docker build -f Dockerfile.tests -t '${TEST_IMAGE}' .; fi"
fi

TEST_ARGS=(
  test "${TEST_PROJECT}"
  --nologo
  --collect:"XPlat Code Coverage"
  --results-directory "${TEST_RESULTS_DIR}"
  "$@"
)

DOCKER_CMD="docker run --rm --network host \
  -v /var/run/docker.sock:/var/run/docker.sock \
  -v '${REMOTE_DIR}:${REMOTE_DIR}' \
  -v hrmanager-test-nuget:/root/.nuget/packages \
  -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
  -e DOTNET_NOLOGO=1 \
  -e TESTCONTAINERS_HOST_OVERRIDE=localhost \
  -w '${REMOTE_DIR}' \
  '${TEST_IMAGE}' dotnet"
for arg in "${TEST_ARGS[@]}"; do
  DOCKER_CMD+=" $(shell_quote "${arg}")"
done

echo "==> Running tests in ${TEST_IMAGE} on ${SERVER}"
set +e
remote "${DOCKER_CMD}"
status=$?
set -e

mkdir -p "${TEST_RESULTS_DIR}"
rsync -az --delete \
  -e "ssh ${SSH_OPTS[*]}" \
  "${SSH_USER}@${SERVER}:${REMOTE_DIR}/${TEST_RESULTS_DIR}/" \
  "./${TEST_RESULTS_DIR}/" || true

if [[ "${status}" -eq 0 && "${SKIP_COVERAGE_GATE:-0}" != "1" ]]; then
  COVERAGE_SCOPE="${COVERAGE_SCOPE:-full}" "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/check-coverage.sh"
fi

exit "${status}"
