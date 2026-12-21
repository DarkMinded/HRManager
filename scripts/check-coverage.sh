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
#   UPDATE_COVERAGE_BASELINE=1  raise the committed ratchet baseline after a
#                               passing run instead of only checking it.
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

BASELINE_FILE="${COVERAGE_BASELINE_FILE:-${REPO_DIR}/scripts/coverage-baseline.env}"

echo "Coverage gate (${COVERAGE_SCOPE}): ${COVERAGE_FILE}"

awk -v scope="${COVERAGE_SCOPE}" -v baseline_file="${BASELINE_FILE}" \
    -v update_baseline="${UPDATE_COVERAGE_BASELINE:-0}" '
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
function load_baseline(    line, idx, key, value) {
  if (baseline_file == "") return
  while ((getline line < baseline_file) > 0) {
    if (line ~ /^#/ || line ~ /^$/) continue
    idx = index(line, "=")
    if (idx == 0) continue
    key = substr(line, 1, idx - 1)
    value = substr(line, idx + 1) + 0
    baseline[key] = value
  }
  close(baseline_file)
}
function ratchet(label, c, t, bc, bt, required,    lp, bp, key) {
  if (!required || t == 0) return
  lp = sprintf("%.1f", pct(c, t)) + 0
  bp = sprintf("%.1f", pct(bc, bt)) + 0
  key = toupper(scope "_" label "_LINE")
  if (key in baseline && lp + 0.000001 < baseline[key]) {
    printf "FAIL  Ratchet %-12s line %.1f%% fell below baseline %.1f%%\n", label, lp, baseline[key]
    failures++
  }
  key = toupper(scope "_" label "_BRANCH")
  if (key in baseline && bp + 0.000001 < baseline[key]) {
    printf "FAIL  Ratchet %-12s branch %.1f%% fell below baseline %.1f%%\n", label, bp, baseline[key]
    failures++
  }
}
function save_baseline(label, c, t, bc, bt, required,    lp, bp) {
  if (!required || t == 0) return
  lp = sprintf("%.1f", pct(c, t)) + 0
  bp = sprintf("%.1f", pct(bc, bt)) + 0
  baseline[toupper(scope "_" label "_LINE")] = lp
  baseline[toupper(scope "_" label "_BRANCH")] = bp
}
function write_baseline(    key, order, i) {
  if (update_baseline != "1" || baseline_file == "") return
  order[1] = "LOCAL_DOMAIN_LINE"; order[2] = "LOCAL_DOMAIN_BRANCH"
  order[3] = "LOCAL_APPLICATION_LINE"; order[4] = "LOCAL_APPLICATION_BRANCH"
  order[5] = "FULL_DOMAIN_LINE"; order[6] = "FULL_DOMAIN_BRANCH"
  order[7] = "FULL_APPLICATION_LINE"; order[8] = "FULL_APPLICATION_BRANCH"
  order[9] = "FULL_OVERALL_LINE"; order[10] = "FULL_OVERALL_BRANCH"
  print "# Coverage ratchet baseline. Raise it with UPDATE_COVERAGE_BASELINE=1." > baseline_file
  for (i = 1; i <= 10; i++) {
    key = order[i]
    if (key in baseline)
      printf "%s=%.1f\n", key, baseline[key] > baseline_file
  }
  close(baseline_file)
  print "Coverage baseline updated: " baseline_file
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
  load_baseline()
  check("Domain", cl["Domain"], tl["Domain"], cb["Domain"], tb["Domain"], 95, 90, 1)
  check("Application", cl["Application"], tl["Application"], cb["Application"], tb["Application"], 90, 80, 1)
  check("Overall", CL, TL, CB, TB, 85, 75, scope == "full")
  ratchet("Domain", cl["Domain"], tl["Domain"], cb["Domain"], tb["Domain"], 1)
  ratchet("Application", cl["Application"], tl["Application"], cb["Application"], tb["Application"], 1)
  ratchet("Overall", CL, TL, CB, TB, scope == "full")
  if (failures > 0) {
    printf "Coverage gate failed (%d check(s) below threshold or baseline).\n", failures
    exit 1
  }
  save_baseline("Domain", cl["Domain"], tl["Domain"], cb["Domain"], tb["Domain"], 1)
  save_baseline("Application", cl["Application"], tl["Application"], cb["Application"], tb["Application"], 1)
  save_baseline("Overall", CL, TL, CB, TB, scope == "full")
  write_baseline()
  printf "Coverage gate passed.\n"
}
' "${COVERAGE_FILE}"
