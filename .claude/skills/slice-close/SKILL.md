---
name: slice-close
description: Finish the open dev-flow slice - verify, update roadmap, domain and lessons, archive the folder. Use for "close the slice", "slice done".
---

# Close a slice

## Verify before closing

1. Run the tests and `dotnet build ReelNest.Api/ReelNest.Api.csproj`; for frontend changes `npx ng build --configuration development` in `ReelNest.Web`.
2. Every example ticked, every manual check confirmed by the user. Do not tick manual checks yourself unless you ran them.
3. Review the diff of the slice (`/code-review`).

Anything failing or unconfirmed: list it and stop. Close anyway only if the user says so: record what stayed open under **Notes**, and add the unconfirmed manual checks to `docs/dev/manual-checks.md` (a section for the run they need, each with the commands to run and what to see).

## Close

1. `slice.md`: status `done`.
2. `roadmap.md`: row `done`, next row `next`.
3. `domain.md`: new words and rules; update the "Enforced in" and "Tested" columns.
4. `lessons.md`: add an entry only for something that cost real time and can happen again.
5. `docs/dev/ideas.md`: add follow-ups that were left out of scope and are still wanted. Gaps and defects go to `docs/dev/known-gaps-and-bugs.md`.
6. Endpoints or screens changed: update `docs/dev/reference.md`, and `docs/user/using.md` when users see it (`docs/dev/README.md` lists what else to keep current). `README.md` and `CLAUDE.md` change only for new rules or commands; keep them short.
7. `lessons.md` over ~3 KB: merge or drop entries that no longer bite.
8. `git mv` the folder to `.dev-flow/archive/<yyyy-mm-dd>-<id>/` (plain `mv` if untracked).

Then offer one commit for the close.

## Night run

While `.night/active` exists, follow `.claude/autonomous.md`:

- Verify step 1 with `pwsh -NoProfile -File scripts/night/nightctl.ps1 gate`. Step 2: manual checks you could
  not run stay open under **Notes** (`Open manual check (overnight): ...`), go to `docs/dev/manual-checks.md`
  as in "Close anyway", and do not stop the close. Step 3: the runner has already reviewed the diff, so skip it.
- Anything else failing: block instead of closing.
- In `roadmap.md` set the row `done`; set a next row `next` only outside the milestone being run. Then read the
  row back (`Select-String`) and report its status as it reads, not as you meant it to; the runner sets it
  `done` anyway if it is still open.
- Do not commit. Write the commit message to `.night/commit-msg.txt`: a Conventional Commit
  (`feat(rest): ...`, `fix(front): ...`; scopes in `CLAUDE.md`), lowercase, imperative, no trailing period,
  saying what the slice delivered, then a body with the roadmap id and the details. The runner commits.
