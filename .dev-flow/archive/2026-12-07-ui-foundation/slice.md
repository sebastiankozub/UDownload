# ui-foundation: Material shell with dark and light themes

Status: done
Roadmap: U1 (M2)   MVP refs: - (decision `002-ui-look.md`)

## Goal

The user can use the app inside a Material layout, a top bar with the menu and a bottom bar, and switch between a dark and a light theme that is remembered.

## Out of scope

- Restyling the pages themselves (tables, forms, filters): `ui-video-search`, `ui-other-pages`. They only have to stay readable in both themes.
- Renaming pages or menu entries: `video-search-page`, `files-page`.
- Own colour palettes; a theme setting per user account (M3).
- The side box: built in `playlist-search`, where it is first used.

## Domain

No domain words: this slice changes only the frame around the pages. UI words used here: **theme** (dark or light), **top bar**, **bottom bar**, **side box**.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | no saved theme, the system prefers dark | the app starts | dark | `theme.spec.ts`: follows the system without a saved choice | [x] |
| 2 | no saved theme, the system prefers light | the app starts | light | same test | [x] |
| 3 | saved `light`, the system prefers dark | the app starts | light: the saved choice wins | `theme.spec.ts`: saved choice wins | [x] |
| 4 | saved value `purple` | the app starts | follows the system | `theme.spec.ts`: unknown saved value is ignored | [x] |
| 5 | dark theme | the theme button is clicked | light, and `light` is saved; again gives dark | `theme.spec.ts`: switching saves the choice | [x] |
| 6 | the app | it is shown | top bar with app name, the current menu links and the theme button; bottom bar; the page in between | `app.component.spec.ts` (replaces the failing scaffold spec) | [x] |
| 7 | the search page while searching | results arrive | the status line and Stop are in the bottom bar | by hand | [x] |
| 8 | every page, both themes | opened | readable: text and links follow the theme, nothing white-on-white | by hand | [x] |
| 9 | the production build | `ng build` | no budget error with Material added | build | [x] |

## Approach

1. `UtubeFront/package.json`: `@angular/material` and `@angular/cdk` 19.2.x (`ng add @angular/material`), animations provider.
2. `UtubeFront/src/styles.css` → `styles.scss` and `angular.json`: `mat.theme` on `html`, `color-scheme` light or dark from a class; page background and text from the theme.
3. `UtubeFront/src/app/theme.ts` (new, plain) and `theme.spec.ts`: choose the start theme, switch, save to `localStorage`.
4. `UtubeFront/src/app/app.component.*`, `app.module.ts`: Material toolbar as top bar (name, links, theme button) and bottom bar, the page between them.
5. `search-stream.component.*`: status line and Stop into the bottom bar.
6. `app.component.spec.ts`: replace the scaffold title spec.
7. Docs: `copilot-instructions.md` (frontend section), `README.md` if it describes the look.

## Manual check

- [x] `npx ng test --watch=false --browsers=ChromeHeadless` green apart from the `FileQualityPickerComponent` scaffold spec; `npx ng build` (production) and the development build clean.
- [x] Theme button switches; reload keeps the choice; with the saved choice removed (devtools, Application → Local storage) the app follows the system setting.
- [x] Every menu page in both themes is readable and works as before.
- [x] A search shows its status and Stop in the bottom bar.

## Notes

- Checked 2026-12-07: npm has `@angular/material` 19.2.19, peer `@angular/core ^19.0.0`; the project has `@angular/core` 19.0.6 and no `@angular/cdk`. The Material 19 theming mixin (`mat.theme`, `color-scheme`) is checked when installing, first step of the implementation.
- Order: the roadmap puts `video-search-page` first; the user started this slice first.
- Decided with the user: the search status and Stop move to the bottom bar; the side box moves to `playlist-search` (decision 002 said this slice).
- Implemented. Examples 1-3, 5 and 6 failed first; 4 passed as soon as written (covered by the check from 3).
- Installed `@angular/material` and `@angular/cdk` 19.2.19. `mat.theme` defaults to theme type `color-scheme`, so one theme gives both modes. No animations provider: toolbar and buttons do not need one.
- No icon font or web font: the theme button uses the characters ☀ / ☾ and the theme a system font stack, so the app makes no request to Google Fonts.
- Production build: 446 kB initial, under the 500 kB warning.
- The running `ng serve` on 64100 kept the old look until restarted (new packages, `styles.scss` in `angular.json`). A second dev server on 64101 showed the frame in both themes, the switch saved `light`, the bottom bar had the status and Stop. Search itself was not tried there (CORS allows only 64100).
- Pages are kept readable by a few global rules in `styles.scss` (table borders, fields that follow the theme); `ui-video-search` and `ui-other-pages` replace them.
- 2026-12-07: manual checks and examples 7 and 8 confirmed by the user ("works"). Review of the diff: no findings. The `FileQualityPickerComponent` scaffold spec still fails (known gap in `IDEAS.md`).
