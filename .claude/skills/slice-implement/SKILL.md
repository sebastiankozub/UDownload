---
name: slice-implement
description: Implement the open dev-flow slice - testable examples test-first (red, green, refactor), then the parts checked by hand such as UI and wiring. Use for "tdd the slice", "implement the slice", "next example".
argument-hint: "[example number | all]"
---

# Implement a slice

Work on the slice in `.dev-flow/slices/*/slice.md`. None open: say so and suggest `slice-new`. Examples not approved by the user: ask first.

Arguments `$ARGUMENTS`: an example number does that one; `all` does every open one and then the rest of the slice; empty does the next open one and stops.

Read `.dev-flow/lessons.md` and the rules named in the slice before starting. Look up other `domain.md` entries by keyword when needed; don't read it whole.

## For each open example

1. **Red**: write one test for this example only. Run it. It must fail on the assertion (or missing behaviour), for the reason you expect. Report the failure line. If it passes right away, say so: the behaviour already exists or the test is wrong.
2. **Green**: the simplest production code that passes. Run the whole test suite.
3. **Refactor**: remove duplication, use the words from `domain.md`, keep tests green.
4. Tick the example in `slice.md`.

## The rest of the slice

Tests don't cover everything. Once every testable example is ticked (with `all`, or when nothing testable is left):

1. Go through **Approach** and implement what no test forced into existence: controller and service wiring, Angular components and templates, Docker, docs.
2. Check that each file named in **Approach** was changed, or say why it didn't need to be.
3. Build backend and frontend.

Stay inside the slice: nothing from **Out of scope**, nothing the slice doesn't mention.

## Rules

- Never change a test just to make it pass. If the example itself is wrong, fix `slice.md` with the user first.
- No calls to YouTube from tests. Use saved `yt-dlp` output as a fixture, without cookies or personal data in it.
- Domain rules live in plain C# types without `Process`, files or HTTP. `yt-dlp` names and flags stay in the adapter.
- Examples marked as manual are not faked with a test. Implement them (see above) and leave the verification for the manual check.
- No test project yet: that is the `test-harness` slice, which creates it before any other TDD.
- Commit only when the user asks, with Conventional Commit messages.

End with: examples done and open, the real test result, and what to check by hand.

## Night run

While `.claude/night/active` exists, follow `.claude/autonomous.md`:

- Examples approved by the night run's `slice-new` (or in an earlier session) count as approved.
- If `.claude/night/review.md` exists, fix every finding in it first, then go on with the open examples.
- Run single test classes while working; at the end run `pwsh -NoProfile -File scripts/night/nightctl.ps1 gate`
  (allow it 10 minutes) instead of separate builds: it must be green.
- An example that is wrong: block; never bend the test or the example to get green.
- Manual checks you cannot run: list them under **Notes** as `Open manual check (overnight): ...`, then finish.
- Do not commit: the runner commits once the slice passes its gate and review.
