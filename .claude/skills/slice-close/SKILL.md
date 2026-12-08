---
name: slice-close
description: Finish the open dev-flow slice - verify, update roadmap, domain and lessons, archive the folder. Use for "close the slice", "slice done".
---

# Close a slice

## Verify before closing

1. Run the tests and `dotnet build UtubeRest/UtubeRest.csproj`; for frontend changes `npx ng build --configuration development` in `UtubeFront`.
2. Every example ticked, every manual check confirmed by the user. Do not tick manual checks yourself unless you ran them.
3. Review the diff of the slice (`/code-review`).

Anything failing or unconfirmed: list it and stop. Close anyway only if the user says so, and record what stayed open under **Notes**.

## Close

1. `slice.md`: status `done`.
2. `roadmap.md`: row `done`, next row `next`.
3. `domain.md`: new words and rules; update the "Enforced in" and "Tested" columns.
4. `lessons.md`: add an entry only for something that cost real time and can happen again.
5. `docs/IDEAS.md`: add follow-ups that were left out of scope and are still wanted. Gaps and defects go to `docs/known gaps & bugs.md`.
6. Endpoints or screens changed: update `docs/reference.md` and `README.md`. `CLAUDE.md` changes only for new rules or commands; keep it short.
7. `lessons.md` over ~3 KB: merge or drop entries that no longer bite.
8. `git mv` the folder to `.dev-flow/archive/<yyyy-mm-dd>-<id>/` (plain `mv` if untracked).

Then offer one commit for the close.
