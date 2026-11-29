#!/bin/sh
# A suppression is how a lint rule gets bypassed, so each one must name what it
# turns off and say why (harness principle 5):
#
#   - `#pragma warning disable` names rule ids and carries a `// reason` on the same line;
#   - `[SuppressMessage(...)]` sets Justification;
#   - an .editorconfig rule set to `none` has a comment on the line above it.
set -u

git rev-parse --git-dir >/dev/null 2>&1 || { echo "verify-suppressions: not in a git repository"; exit 1; }

hits="$(mktemp)"
trap 'rm -f "$hits"' EXIT
status=0

search() {
	git grep --untracked --no-recurse-submodules "$@" >"$hits"
	rc=$?
	if [ "$rc" -gt 1 ]; then
		echo "verify-suppressions: git grep failed (exit $rc)"
		exit 2
	fi
}

search -nE '#pragma[[:space:]]+warning[[:space:]]+disable' -- '*.cs'
bad="$(grep -vE '#pragma[[:space:]]+warning[[:space:]]+disable[[:space:]]+[A-Z]+[0-9]+[^/]*//[[:space:]]*[^[:space:]]' "$hits")"
if [ -n "$bad" ]; then
	echo "$bad"
	echo "verify-suppressions: '#pragma warning disable' needs rule ids and a '// reason' on the same line"
	status=1
fi

search -nE '\[(assembly:[[:space:]]*)?SuppressMessage\(' -- '*.cs'
bad="$(grep -v 'Justification[[:space:]]*=' "$hits")"
if [ -n "$bad" ]; then
	echo "$bad"
	echo "verify-suppressions: [SuppressMessage] needs Justification = \"...\""
	status=1
fi

for f in $(git ls-files --cached --others --exclude-standard -- '.editorconfig' '*/.editorconfig'); do
	awk -v f="$f" '
		/severity[[:space:]]*=[[:space:]]*none/ && prev !~ /^[[:space:]]*[#;]/ { print f ":" NR ": " $0; bad = 1 }
		{ prev = $0 }
		END { exit bad }
	' "$f" || { echo "verify-suppressions: an .editorconfig rule set to none needs a comment above it saying why"; status=1; }
done

exit "$status"
