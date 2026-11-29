# Refactoring

Speed drops when every change works inside the existing shape: one more
parameter, one more branch, one more copy. Agent-written code does this far more
than human code: it removes duplication about a twelfth as often, and the third
step of red-green-refactor rarely starts on its own. So look for a change that
routed **around** a constraint instead of moving it.

## Signals

| Signal | The structural alternative |
| --- | --- |
| A boolean parameter or config switch so one caller behaves differently | Two functions, or a parameter that names the behaviour |
| A branch added to a function that already branched on the same question | One dispatch, decided once |
| Logic copied to a second place | Lift it into one |
| A special case in a caller because the callee could not express it | Let the callee express it |
| A flag threaded through several layers to reach one decision | Move the decision to where the data is |
| A file past the size limit, or one every change touches | Split by responsibility, e.g. routes per feature, one migration per file |

## Priority when checks pull apart

Simple design, in order (Kent Beck): passes the tests, reveals intention, no
duplication, fewest elements. Duplication means duplicated *knowledge*: two
blocks that look alike but would change for different reasons are not
duplication, and merging them couples them. Fewest elements is the check against
building for a future that has not arrived: no interface, factory, base class or
option with a single caller, no layer that only forwards.

## When you cannot change the structure now

Say so in the report: name the alternative and what it would cost. Taking the
shortcut is sometimes right; taking it silently leaves nobody able to decide.

## Bounds

- Do not ask for, or do, a refactor larger than the change itself.
- Pre-existing structure the change only touched is not this change's finding.
- Abstraction added to satisfy a review, not the problem, is the opposite
  failure. One alternative the author can decline beats three to argue with.

## The size gate

`verify-size` fails a non-test source file over the limit. `.size-allowlist`
holds files already over it as `<lines> <path>`; the number is a ceiling that
must be lowered whenever the file shrinks, so the list only gets shorter.
Adding a new entry is weakening the gate. Split the file.
