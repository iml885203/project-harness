# app

A minimal Go command that greets a name. It exists to show
`templates/AGENTS.md` filled in for Go.

## The gate

```
make COMMON=. hooks    # once, from the standalone repository root
make COMMON=. verify
```

`verify` runs the full gate. Use `make COMMON=. verify-fast` for iterating. When a
gate fails, its message says what to fix. If a gate is wrong, say so; do not
lower a threshold, add a `nolint` or weaken an assertion. Sizing an
environment (runner, workers, its total budget) is fine with the reason
written down.

## Invariants

- **A blank name is refused, never greeted.**
  Tests: `TestABlankNameIsRefusedNotGreeted` (greet),
  `TestRunWithNoNameFailsAndWritesNothing` (cmd/app).

## Gotchas

- User output goes through the `io.Writer` passed to `run`; `fmt.Print*` and
  `log.*` are refused by lint, so tests capture output without a process.
- Every test calls `t.Parallel()` and runs shuffled, twice in CI: no shared
  state between tests, no ordering by timestamp.

## Structure

```
cmd/app/          wires os.Args and stdout into run; no behaviour of its own
internal/greet/   the greeting rule (no I/O)
```

## Conventions

- Commits: `type(scope): description`, English.
- Comments state a reason or an invariant, never restate the code.
