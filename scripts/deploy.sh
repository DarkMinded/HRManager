#!/usr/bin/env bash
set -euo pipefail

# Deploy HRManager to a remote Docker host over SSH.
#
# Usage:
#   SERVER=hr.example.com SSH_USER=deploy ./scripts/deploy.sh
#
# Optional:
#   REMOTE_DIR=/opt/hrmanager   (default)
#   DOCKER="sudo docker"        (default: docker; use sudo if the user is not in the docker group)
#   SSH_KEY=~/.ssh/id_ed25519   (default: SSH default key)
#
# 192.168.1.8 is the dedicated test-only host; never deploy production
# containers there. See README.md for production environment and secret
# handling requirements.

SERVER="${SERVER:?Set SERVER, e.g. SERVER=hr.example.com}"
SSH_USER="${SSH_USER:?Set SSH_USER, e.g. SSH_USER=deploy}"
if [[ "${SERVER}" == "192.168.1.8" ]]; then
  echo "Refusing to deploy to ${SERVER}: this is the dedicated test-only host." >&2
  exit 1
fi
REMOTE_DIR="${REMOTE_DIR:-/opt/hrmanager}"
DOCKER="${DOCKER:-docker}"
SSH_OPTS=(-o BatchMode=yes -o ConnectTimeout=10)
[[ -n "${SSH_KEY:-}" ]] && SSH_OPTS+=(-i "${SSH_KEY}")

remote() {
  ssh "${SSH_OPTS[@]}" "${SSH_USER}@${SERVER}" "$@"
}

echo "==> Ensuring ${REMOTE_DIR} exists on ${SERVER}"
remote "sudo mkdir -p '${REMOTE_DIR}' && sudo chown \$(id -u):\$(id -g) '${REMOTE_DIR}'"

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

echo "==> Ensuring .env exists"
remote "cd '${REMOTE_DIR}' && if [ ! -f .env ]; then \
  cp .env.example .env && \
  sed -i \"s/^POSTGRES_PASSWORD=.*/POSTGRES_PASSWORD=\$(openssl rand -hex 16)/\" .env && \
  echo 'Generated .env with a random PostgreSQL password'; \
fi && chmod 600 .env"

echo "==> Building and starting containers"
remote "cd '${REMOTE_DIR}' && ${DOCKER} compose build --pull && ${DOCKER} compose up -d --remove-orphans"

echo "==> Status"
remote "cd '${REMOTE_DIR}' && ${DOCKER} compose ps"

echo "==> API health"
API_PORT_REMOTE="$(remote "grep -E '^API_PORT=' '${REMOTE_DIR}/.env' | cut -d= -f2" || true)"
if ! remote 'for i in $(seq 1 30); do if curl -fsS --max-time 2 "http://localhost:'"${API_PORT_REMOTE:-8080}"'/health/ready"; then echo; exit 0; fi; sleep 2; done; exit 1'; then
  echo "API did not become healthy"
  remote "cd '${REMOTE_DIR}' && ${DOCKER} compose logs api --tail 40"
  exit 1
fi
echo "Done. API: http://${SERVER}:${API_PORT_REMOTE:-8080}"
