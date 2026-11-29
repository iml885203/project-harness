#!/bin/sh
# Runs the timing probe in a disposable standalone copy of the example.
set -eu

root=$(cd "$(dirname "$0")/.." && pwd)
scratch=$(cd "${1:?usage: sh tests/verify-dotnet-timing.sh SCRATCH_DIRECTORY}" && pwd)
work=$(mktemp -d "$scratch/dotnet timing.XXXXXX")
mkdir "$work/project"
cp -R "$root/examples/dotnet/." "$work/project/"
cp -R "$root/common/.githooks" "$root/common/scripts" "$work/project/"
cp "$root/tests/fixtures/dotnet/TimingProbe.cs" "$work/project/tests/App.Tests/"
cd "$work/project"
git init -q
git add .
export HUSKY=0 COMMON=.

TIMING_PROBE_SLOW=0 dotnet run build.cs -- verify >"$work/fast.log" 2>&1 || {
    cat "$work/fast.log"
    exit 1
}
for name in 'MeasuresEachTheoryCase(name: "fast case")' 'MeasuresEachTheoryCase(name: "slow case")' 'MeasuresFact'; do
    awk -v name="$name" '
        /^verify-test-time:/ && index($0, name) && $2 <= 5 { count++ }
        END { exit count != 1 }
    ' "$work/fast.log" || { cat "$work/fast.log"; exit 1; }
done

if TIMING_PROBE_SLOW=1 dotnet run build.cs -- verify >"$work/slow.log" 2>&1; then
    cat "$work/slow.log"
    exit 1
fi
awk '
    /^verify: test units over 5s:/ { report = 1; next }
    report && $1 >= 7 && /MeasuresEachTheoryCase\(name: "slow case"\)/ { theory++ }
    report && $1 >= 7 && /MeasuresFact$/ { fact++ }
    END { exit theory != 1 || fact != 1 }
' "$work/slow.log" || { cat "$work/slow.log"; exit 1; }

printf '%s\n' '#!/bin/sh' 'case "$1" in' \
    '    verify-precommit|verify-prepush) exit 0 ;;' \
    '    verify-slowest) exec dotnet run build.cs -- verify-slowest ;;' \
    'esac' 'exit 2' > no-timings
chmod +x no-timings
if VERIFY_RUNNER=./no-timings sh scripts/verify-budget.sh >"$work/missing.log" 2>&1; then
    cat "$work/missing.log"
    exit 1
fi
grep -F 'verify-slowest: no test timing records in captured output' "$work/missing.log"
grep -F 'verify: could not determine test unit timings' "$work/missing.log"

dotnet sln App.slnx remove tests/App.Tests/App.Tests.csproj
if dotnet run build.cs -- test >"$work/no-results.log" 2>&1; then
    cat "$work/no-results.log"
    exit 1
fi
grep -F 'test: no executed test timings in VSTest TRX results' "$work/no-results.log"
echo "Timing regression passed. Logs are in $work"
