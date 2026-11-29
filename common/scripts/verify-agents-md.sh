#!/bin/sh
# Keeps the AGENTS.md files true and the root one short (harness principles 8 and 14).
#
#   - Every test named on a "Tests:" line must exist. A renamed test otherwise
#     leaves the invariant pointing at nothing while the list still reads as a spec.
#   - The root AGENTS.md stays under VERIFY_AGENTS_LINES lines (default 150). It
#     loads into every session and every parallel agent edits it; detail for one
#     area belongs in that directory's own AGENTS.md.
#
# A test exists when its name appears as a word in a non-Markdown file.
set -u

git rev-parse --git-dir >/dev/null 2>&1 || { echo "verify-agents-md: not in a git repository"; exit 1; }

max="${VERIFY_AGENTS_LINES:-150}"
status=0

if [ -f AGENTS.md ]; then
	lines="$(wc -l <AGENTS.md | tr -d ' ')"
	if [ "$lines" -gt "$max" ]; then
		echo "verify-agents-md: AGENTS.md is $lines lines, over $max: move area detail into that directory's AGENTS.md"
		status=1
	fi
fi

# A "Tests:" entry may wrap; it runs until a blank line, a list item or a heading.
names="$(git ls-files --cached --others --exclude-standard -- 'AGENTS.md' '**/AGENTS.md' | sort -u | while IFS= read -r f; do
	[ -f "$f" ] && awk '
		/Tests:/ { on = 1; $0 = substr($0, index($0, "Tests:")) }
		on && (/^[[:space:]]*$/ || /^[[:space:]]*[-*+] / || /^#/) && !/Tests:/ { on = 0 }
		on { while (match($0, /`[^`]+`/)) { print substr($0, RSTART + 1, RLENGTH - 2); $0 = substr($0, RSTART + RLENGTH) } }
	' "$f"
done | sort -u)"

[ -n "$names" ] || exit "$status"

# One git grep for every name (one per name took 25s for 400 names): the names
# that appear come back once each, and the rest are missing.
wanted="$(mktemp)"
found="$(mktemp)"
trap 'rm -f "$wanted" "$found"' EXIT
printf '%s\n' $names | sort -u >"$wanted"
git grep --untracked --no-recurse-submodules -hoFw -f "$wanted" -- ':!*.md' >"$found"
rc=$?
if [ "$rc" -gt 1 ]; then
	echo "verify-agents-md: git grep failed (exit $rc)"
	exit 2
fi
sort -u -o "$found" "$found"

for name in $(comm -23 "$wanted" "$found"); do
	echo "verify-agents-md: invariant names test $name, which does not exist"
	status=1
done

exit "$status"
