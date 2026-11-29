# Testing

## Pick the layer by what the code is

| Layer | What it covers | How |
| --- | --- | --- |
| Rule | Pure decisions, no I/O | Beside the code; a table test that covers every case |
| Integration | A module with its real collaborators | Fake only what is external (an HTTP server, an executable). Internal handlers and services are covered here, not separately |
| Boundary | Translation to and from a third party | Recorded real payloads under `testdata/`; no network |
| End-to-end | A flow across deployables | Few and deliberate; not in `verify`, run in its own CI job |

A test that will not fit any layer means the code mixes a rule with I/O. Split
the code, not the test.

A test that still passes with its assertion deleted is worse than none: it
reads as coverage. Check that a new test fails when the behaviour breaks.

## Order and time

Tests run in parallel and shuffled, and CI runs them twice. A test that writes
in map order and asserts on second-resolution timestamps passes on a laptop and
fails on a slow runner, on someone else's change. So:

- No state shared between tests unless the lint exemption names the global.
- Never assert an order the code does not guarantee.
- Inject the clock and the limits; never sleep for real.

## A unit over the time budget

A single test over 5 seconds is usually waiting for real. Use a fake clock or a
short injected timeout. When a test waits on a process or a condition, wait for
the event (a channel, a readiness line, a poll with a deadline), never a fixed
sleep.

When the total budget fails but no unit does, the suite is too serial or the
machine is undersized: parallelize, or set that environment's budget with the
reason beside it.

## Helpers lie quietly

A shared helper with a wrong argument (a token passed as a username) keeps every
test green while testing the wrong thing. When a helper sets up identity,
time, or permissions, give it one test of its own that asserts what it set.
