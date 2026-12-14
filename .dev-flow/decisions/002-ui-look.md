# 002: Angular Material with dark and light themes

Status: accepted
Date: 2026-12-07 (more themes, admin-managed and chosen per user, added 2026-12-08)

## Problem

The user wants the app to look better. Playlist and channel search add two pages and a side panel, which would have to be restyled if the look came later.

## Options

| Option | For | Against |
|---|---|---|
| A. Angular Material | ready tables, form fields, side panel, theming | new dependency, recognisable look |
| B. Tailwind CSS | any look | every component designed by hand, classes in templates |
| C. Plain CSS | no dependency | most work |
| Do nothing | | the look stays |

## Decision

A, without a ready-made template: Material's own components and theming, with little custom CSS. A template such as ng-matero brings an admin-dashboard structure we would mostly remove.

Minimum for the better look:

- A dark and a light theme, switched from the top bar (CSS `color-scheme`); the choice is remembered in the browser, the first visit follows the system.
- Top bar: app name, menu, theme switch.
- Bottom bar: status and buttons of the current page, e.g. search status, result count, Stop.
- Side box on the right: the videos of a clicked playlist or channel. Built in `playlist-search`, where it is first used.

After the minimum (added 2026-12-08):

- Several colour themes, each with a dark and a light variant, built on Material's theming (`--mat-sys-*` system variables), still no ready-made template.
- The admin enables and disables themes, sets the default for everyone and can add an own theme from a few colours; stored in the app's database (M3), with the default also settable in `.env`.
- Each profile has a theme among the enabled ones, kept with the profile in every mode (decision 005). The dark/light switch stays as it is.

## Not doing

- A ready-made template.
- Fonts, layout or density per theme: a theme only changes colours.
- Changing what any page does.

## Risks and how we check them

| Risk | Experiment or test | Result |
|---|---|---|
| Material version must match Angular 19, in NgModule style | install and build in `ui-foundation` | open |
| A table with thousands of rows gets slow | try a large search in `ui-video-search` | open |
| An admin-made theme needs palettes generated at build time | spike in `theme-admin`: set the `--mat-sys-*` variables at runtime from a few colours | done in UI-5 `themes` (2026-12-14): `@material/material-color-utilities` builds them from two seeds; for Azure primary and tertiary match `mat.theme` exactly, four surface tones differ by one step in one channel (`theme-colours.spec.ts`) |
| A user's theme flashes the default before it loads | test in `user-theme`: apply the stored theme before the first render | done in UI-7 `user-theme` (2026-12-14): `main.ts` applies the seeds shown last in this browser before Angular renders; recorded from the first frame in dark and light, the profile's theme and never another (manual check). A browser where another profile was shown last shows that theme until the profiles are read |

## Slices

1. `ui-foundation`
2. `ui-video-search`
3. `ui-other-pages`
4. `ui-responsive`
5. `more-themes`
6. `theme-admin` (merged into `more-themes` as UI-5 `themes`)
7. `user-theme` (done as UI-7)
