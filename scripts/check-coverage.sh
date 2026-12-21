#!/usr/bin/env bash
set -euo pipefail

# Coverage gate for HRManager.
#
# Usage:
#   ./scripts/check-coverage.sh [coverage.cobertura.xml]
#   COVERAGE_SCOPE=local ./scripts/check-coverage.sh
#
# Environment:
#   COVERAGE_FILE   path to Cobertura XML (defaults to newest under TestResults/)
#   COVERAGE_SCOPE  full (default) enforces Domain, Application, and Overall;
#                   local enforces Domain and Application only (integration tests
#                   are not run in the local TDD loop).
#
# Excludes EF migrations, generated/designer files, build output, and composition
# roots (Program.cs) as required by the testing plan.

REPO_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
COVERAGE_FILE="${1:-${COVERAGE_FILE:-}}"
COVERAGE_SCOPE="${COVERAGE_SCOPE:-full}"

if [[ -z "${COVERAGE_FILE}" ]]; then
  COVERAGE_FILE="$(find "${REPO_DIR}/TestResults" -name 'coverage.cobertura.xml' -printf '%T@ %p\n' 2>/dev/null | sort -nr | head -1 | cut -d' ' -f2- || true)"
fi

if [[ -z "${COVERAGE_FILE}" || ! -f "${COVERAGE_FILE}" ]]; then
  echo "Coverage file not found. Run tests with coverage collection first." >&2
  exit 1
fi

case "${COVERAGE_SCOPE}" in
  full|local) ;;
  *)
    echo "Unsupported COVERAGE_SCOPE '${COVERAGE_SCOPE}'. Use 'full' or 'local'." >&2
    exit 1
    ;;
esac

echo "Coverage gate (${COVERAGE_SCOPE}): ${COVERAGE_FILE}"

awk -v scope="${COVERAGE_SCOPE}" '
function attr(line, key,    pat, i, s) {
  pat = key "=\""
  i = index(line, pat)
  if (i == 0) return ""
  s = substr(line, i + length(pat))
  i = index(s, "\"")
  if (i == 0) return ""
  return substr(s, 1, i - 1)
}
function excluded(f) {
  return (f ~ /(^|\/)Migrations\//) \
      || (f ~ /(^|\/)obj\//) \
      || (f ~ /\.generated\./) \
      || (f ~ /Designer\.cs$/) \
      || (f ~ /ModelSnapshot\.cs$/) \
      || (f ~ /(^|\/)Program\.cs$/)
}
function pct(c, t) {
  if (t == 0) return 100
  return c * 100 / t
}
function check(label, c, t, bc, bt, minLine, minBranch, required,    lp, bp, ok) {
  if (t == 0) {
    if (required) {
      printf "FAIL  %-12s no covered source files found\n", label
      failures++
    }
    return
  }
  lp = pct(c, t)
  bp = pct(bc, bt)
  ok = (lp + 0.000001 >= minLine) && (bp + 0.000001 >= minBranch)
  if (!required) {
    printf "INFO  %-12s line %5.1f%% (min %d%%), branch %5.1f%% (min %d%%)\n", label, lp, minLine, bp, minBranch
    return
  }
  printf "%s  %-12s line %5.1f%% (%d/%d, min %d%%), branch %5.1f%% (%d/%d, min %d%%)\n", \
    ok ? "PASS" : "FAIL", label, lp, c, t, minLine, bp, bc, bt, minBranch
  if (!ok) failures++
}
/<package / { pkg = attr($0, "name") }
/<class / {
  f = attr($0, "filename")
  keep = !excluded(f)
  if (keep) {
    if (pkg ~ /^HRManager\.Domain/) group = "Domain"
    else if (pkg ~ /^HRManager\.Application/) group = "Application"
    else group = "Other"
  }
}
/<line / {
  if (!keep) next
  hits = attr($0, "hits") + 0
  tl[group]++
  if (hits > 0) cl[group]++
  TL++
  if (hits > 0) CL++
  cc = attr($0, "condition-coverage")
  if (cc != "") {
    i = index(cc, "(")
    if (i > 0) {
      s = substr(cc, i + 1)
      i = index(s, "/")
      if (i > 0) {
        cov = substr(s, 1, i - 1) + 0
        s2 = substr(s, i + 1)
        i2 = index(s2, ")")
        tot = (i2 > 0 ? substr(s2, 1, i2 - 1) : s2) + 0
        cb[group] += cov
        tb[group] += tot
        CB += cov
        TB += tot
      }
    }
  }
}
END {
  failures = 0
  check("Domain", cl["Domain"], tl["Domain"], cb["Domain"], tb["Domain"], 95, 90, 1)
  check("Application", cl["Application"], tl["Application"], cb["Application"], tb["Application"], 90, 80, 1)
  check("Overall", CL, TL, CB, TB, 85, 75, scope == "full")
  if (failures > 0) {
    printf "Coverage gate failed (%d threshold group(s) below minimum).\n", failures
    exit 1
  }
  printf "Coverage gate passed.\n"
}
' "${COVERAGE_FILE}"
