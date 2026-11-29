#!/bin/sh
# Runs the verify steps and holds them to two budgets (harness principle 4):
#
#   - VERIFY_UNIT_BUDGET (default 5s): no single test may take longer. A unit
#     is one test, never a package or a test class, whose time grows with its
#     test count. This
#     is the design gate: a slow unit is really waiting instead of using a fake
#     clock or a short timeout.
#   - VERIFY_BUDGET (default 60s): the whole run. This measures the machine as
#     much as the code, so each environment sets its own, with the reason
#     written beside it.
#
# Either overrun names the slowest test units. verify-fast does not go through
# here and has no limit.
#
# Language-neutral: tasks run through the language's own task runner, named by
# VERIFY_RUNNER or the one-line file .verify-runner (make when neither is set).
# Each test's own time is read by its verify-slowest task, which gets the captured output's path in the
# LOG environment variable and prints "<seconds> <unit>" lines, slowest first.
set -u

runner="${VERIFY_RUNNER:-$(cat .verify-runner 2>/dev/null || echo make --no-print-directory)}"

budget="${VERIFY_BUDGET:-60}"
unit_budget="${VERIFY_UNIT_BUDGET:-5}"
out="$(mktemp)"
trap 'rm -f "$out"' EXIT
start="$(date +%s)"

status=0
{ $runner verify-precommit && $runner verify-prepush; } >"$out" 2>&1 || status=1
cat "$out"
elapsed=$(($(date +%s) - start))

echo "verify: ${elapsed}s (budget ${budget}s, ${unit_budget}s per test unit)"
if [ "$status" -ne 0 ]; then
	exit 1
fi

if ! slowest="$(LOG="$out" $runner verify-slowest)"; then
	echo "verify: could not determine test unit timings"
	exit 1
fi
slow_units="$(printf '%s\n' "$slowest" | awk -v b="$unit_budget" '$1 + 0 > b + 0')"
if [ -n "$slow_units" ]; then
	echo "verify: test units over ${unit_budget}s:"
	printf '%s\n' "$slow_units"
	echo "verify: use a fake clock or a short timeout instead of waiting; wait for the event, never a fixed sleep."
	exit 1
fi
if [ "$elapsed" -gt "$budget" ]; then
	echo "verify: over the time budget. Slowest test units:"
	printf '%s\n' "$slowest"
	echo "verify: no unit is over its own budget, so look at the total: fewer serial tests, or an environment budget sized for this machine."
	exit 1
fi
