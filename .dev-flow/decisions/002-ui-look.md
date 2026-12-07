# 002: Angular Material with dark and light themes

Status: accepted
Date: 2026-12-07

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
- Side box on the right: the videos of a clicked playlist or channel. `ui-foundation` builds the empty box; `playlist-search` fills it.

## Not doing

- A ready-made template.
- Own colour palettes beyond the two themes.
- Changing what any page does.

## Risks and how we check them

| Risk | Experiment or test | Result |
|---|---|---|
| Material version must match Angular 19, in NgModule style | install and build in `ui-foundation` | open |
| A table with thousands of rows gets slow | try a large search in `ui-video-search` | open |

## Slices

1. `ui-foundation`
2. `ui-video-search`
3. `ui-other-pages`
