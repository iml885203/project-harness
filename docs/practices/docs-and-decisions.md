# Docs and decisions

## Docs describe what is true now

No version logs, no "was / used to / changed to", no dated change notes. History
lives in git log and the issues. When something changes, rewrite the doc to the
new state. Something not yet supported is also current state: say so and link
the issue.

`verify-docs` refuses changelog or history headings and headings or list items
that start with a date. History written in a sentence cannot be caught without
false alarms, so that part is on you.

## Comments

A comment states a reason the code cannot show: why this approach and not the
obvious one, what was tried and failed, a dependency bug being worked around, an
ordering requirement no signature expresses. Anything else is a signal:

| Comment | Fix |
| --- | --- |
| Restates the code | Delete it |
| Explains what a block does | Extract a function whose name says it |
| Labels a section | That section is a function |
| Explains a bare value | A named constant |
| Narrates the change ("fixed the redirect bug") | Commit message |

Doc comments on a public interface state a contract for someone who should not
have to read the implementation; they stay.

## Choose the long-term solution

Build what you would keep. If it is too big or blocked, open an issue that
describes it rather than shipping a workaround. Hiding a limitation behind the
long-term interface is fine (a field whose source is a constant for now);
hard-coding it through a shortcut is not.

A work marker names the issue that tracks it: `TODO(#12)` or
`TODO(https://...)`. `verify-docs` refuses one without.

## Every change serves `docs/goal.md`

An issue states which problem in `docs/goal.md` it serves. A change that serves
none is out of scope. When two options conflict, the principles in `goal.md`
decide.
