---
name: slice-tdd
description: Implement the open dev-flow slice test-first, one example at a time (red, green, refactor). Use for "tdd the slice", "implement the slice", "next example".
argument-hint: "[example number | all]"
---

# Implement a slice test-first

Work on the slice in `.dev-flow/slices/*/slice.md`. None open: say so and suggest `slice-new`. Examples not approved by the user: ask first.

Arguments `$ARGUMENTS`: an example number does that one; `all` does every open one; empty does the next open one and stops.

Read `.dev-flow/lessons.md` and the rules named in the slice before starting.

## For each open example

1. **Red**: write one test for this example only. Run it. It must fail on the assertion (or missing behaviour), for the reason you expect. Report the failure line. If it passes right away, say so: the behaviour already exists or the test is wrong.
2. **Green**: the simplest production code that passes. Run the whole test suite.
3. **Refactor**: remove duplication, use the words from `domain.md`, keep tests green.
4. Tick the example in `slice.md`.

## Rules

- Never change a test just to make it pass. If the example itself is wrong, fix `slice.md` with the user first.
- No calls to YouTube from tests. Use saved `yt-dlp` output as a fixture, without cookies or personal data in it.
- Domain rules live in plain C# types without `Process`, files or HTTP. `yt-dlp` names and flags stay in the adapter.
- Examples marked as manual are not faked with a test; leave them for the manual check.
- No test project yet: that is the `test-harness` slice, which creates it before any other TDD.
- Commit only when the user asks, with Conventional Commit messages.

End with: examples done and open, the real test result, and what to check by hand.
