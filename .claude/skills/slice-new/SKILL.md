---
name: slice-new
description: Start the next dev-flow slice - create .dev-flow/slices/<id>/slice.md and shape it with the user before any code. Use for "new slice", "start slice <id>", "what's next on the roadmap, let's start".
argument-hint: "[slice-id]"
---

# Start a slice

Slice id from the arguments: `$ARGUMENTS`. If empty, take the first row of `.dev-flow/roadmap.md` whose status is `next`, then `todo`.

## Read first

- the slice's row in `.dev-flow/roadmap.md`, and `lessons.md`,
- in `domain.md`, only the sections for this slice's area: search by keyword, don't read them whole,
- the code the slice touches.

## Checks

- A folder already exists in `.dev-flow/slices/`: stop and say which one is open. Continue it or close it first.
- The id is not in the roadmap: ask whether to add it.

## Do

1. Copy `.dev-flow/templates/slice.md` to `.dev-flow/slices/<id>/slice.md`.
2. Fill it from what you read:
   - **Goal**: one sentence about what the user can do.
   - **Out of scope**: what a reader might expect but will not get.
   - **Domain**: words and rules from `domain.md`. Add missing ones there.
   - **Examples**: concrete given / when / then rows, smallest first, including the failure and edge cases. Name the test for each row. Mark rows that can only be checked by hand.
   - **Approach**: files to touch, in order. Verify they exist.
   - **Manual check**: what to click and what to see.
   - Check each example's expected result against `domain.md` rules and the decisions it touches: an example that expects what a rule rules out can only fail later.
3. Verify assumptions about `yt-dlp` or other external behaviour in the container before relying on them; note the result under **Notes**.
4. Set the roadmap row to `in progress`.
5. Ask only about decisions that change the examples, then show the example list and wait for approval.

Do not write production code or tests in this skill. A slice with more than about ten examples is too big: propose a split.

## Night run

While `.claude/night/active` exists, follow `.claude/autonomous.md` instead of asking:

- An open slice folder: do not stop; the runner continues it with `slice-implement`.
- Step 3: check `yt-dlp` only with `docker exec` in an already running `reelnest-api` container; otherwise
  rely on fixtures, or block when the examples depend on behaviour nobody has seen.
- Decisions that change the examples: take the answer the docs point to (the roadmap row's "Decided before
  the night run" note first) and record it under **Notes** as `Decided overnight: ...`, or block. Approve the
  example list yourself.
- An id not in the roadmap, or a slice over about ten examples whose row doesn't accept the size: block.
- Set the roadmap row to `in progress` as usual; do not suggest or create a branch: the runner owns git.
