# app

A minimal .NET command that greets a name. It exists to show
`templates/AGENTS.md` filled in for .NET.

## The gate

```
dotnet restore App.slnx   # installs pre-commit and pre-push with Husky.Net
COMMON=. dotnet run build.cs -- verify
```

`verify` runs the full gate (judge the exit status, never output piped
through tail); `verify-fast` is for iterating. When a gate fails, its
message says what to fix. If a gate is wrong, say so; do not lower a
threshold, disable an analyzer or weaken an assertion. Sizing an environment
(runner, its total budget) is fine with the reason written down.

## Invariants

- **A blank name is refused, never greeted.**
  Tests: `ABlankNameIsRefusedNotGreeted` (rule),
  `RunWithNoNameFailsAndWritesNothing` (Cli).

## Gotchas

- Lint runs at build (`TreatWarningsAsErrors`, `EnforceCodeStyleInBuild` in `Directory.Build.props`), so pre-commit only checks whitespace and pre-push can still refuse. Do not add `dotnet format style` to pre-commit: it needs the compiler.
- Suppressions: `#pragma warning disable` names rule ids and has a `// reason` on the same line; `[SuppressMessage]` needs `Justification`; an `.editorconfig` rule set to `none` has a comment above it (`verify-suppressions`).
- `BannedSymbols.txt` refuses `Console`, `new HttpClient()`, `Random`, `Thread.Sleep`, `Task.Wait`, `Task<T>.Result`. Output goes through the `TextWriter` passed to `Cli.Run`; only `Program.cs` touches the real streams.
- Hooks install in `Directory.Solution.targets` after a solution restore, only when `HUSKY` is not `0` and this directory has its own `.git` (inside the harness repo it deliberately does nothing). `.husky/*` delegate to `.githooks/*`; do not duplicate the task list there.
- After changing a `PackageReference`, run `dotnet restore --force-evaluate` to update `packages.lock.json`, or `verify-deps` refuses.
- xUnit runs test collections in parallel; each test class is its own collection, tests inside one class run in sequence. Share no static state between classes. There is no shuffle.
- Test names are full PascalCase sentences (CA1707 refuses underscores).

## Structure

```
src/App/          Greeting.cs the rule (no I/O), Cli.cs Run(args, output, error), Program.cs wiring only
tests/App.Tests/  GreetingTests (table via [Theory]), CliTests (Run end to end, no process)
build.cs          task entry (.NET 10 file-based app); source for verify-size; its `Console` use has a reasoned `#pragma`
scripts/          verify-suppressions.sh
```

## Conventions

- Commits: `type(scope): description`, English.
- Comments state a reason or an invariant, never restate the code.
