# Instruction files, skills and gate messages

Source: [The new rules of context engineering for Claude 5 generation models](https://claude.dev/blog/the-new-rules-of-context-engineering-for-claude-5-generation-models/),
and what a ~10-agent project hit in practice (a 67 KB `CLAUDE.md` changed in 47
of 117 commits).

## AGENTS.md is an index of gotchas

Every session loads it and every parallel agent edits it. Each extra rule costs
context, merge conflicts, and the model's effort reconciling instructions that
pull against each other.

- Root `AGENTS.md`: what the repo is for, the gate, the invariants with their
  tests, and the gotchas you cannot see from the code. `verify-agents-md` caps
  it at 150 lines.
- Rules for one area go in that directory's `AGENTS.md`; it loads when an agent
  reads a file there.
- Leave out what the file tree shows, what a gate already enforces, and what
  any competent engineer would do anyway.
- Reserve strong wording for things that really break. A wall of MUST and NEVER
  makes the real hazards indistinguishable from preferences.

Use `AGENTS.md` only, no `CLAUDE.md`. Claude Code reads `AGENTS.md` natively,
but skips it whenever a `CLAUDE.md`, `.claude/CLAUDE.md` or `CLAUDE.local.md`
exists in the working directory or above. Where `AGENTS.md` support is
unavailable (Bedrock, Vertex, Foundry), a `CLAUDE.md` holding `@AGENTS.md` is
the fallback.

## A rule that matters becomes a gate, and the gate's message is the instruction

The agent reads the failure message at the moment it matters, so write it as
the fix: what is wrong, where, and what to do ("big.go: 700 lines, over the
600-line limit: split it by responsibility"), not just "check failed".

## When judgment belongs in a skill

Use a skill for a recognizable, recurring task where non-obvious guidance
changes decisions or improves a verifiable outcome. Keep policy explanations
and background in plain docs; judgment alone does not warrant another skill.
Prefer routing to an existing skill's reference when the task already fits.
Keep the trigger specific and load only the relevant reference. Validate with
realistic requests that should and should not trigger it, checking behavior
and outcomes rather than wording alone.

## Interfaces over examples

Examples narrow what the model tries. A script or Makefile target with
expressive parameters, an enum of valid states, or a single clear rule does
more than a page of samples. Specs work best as code: a test suite, an HTML
mockup, a function to port.

## Invariants are named by their tests

Each invariant in `AGENTS.md` lists the tests that hold it, named as full
sentences so the list reads as a spec. `verify-agents-md` fails when a listed
test no longer exists.
