import { ColourTheme } from './service/utube.service';
import { colourVariables, themeColours } from './theme-colours';

export type Theme = 'dark' | 'light';

export function startTheme(saved: string | null, systemPrefersDark: boolean): Theme {
  if (saved === 'dark' || saved === 'light') {
    return saved;
  }

  return systemPrefersDark ? 'dark' : 'light';
}

export const themeStorageKey = 'theme';

export function switchTheme(current: Theme, storage: Pick<Storage, 'setItem'>): Theme {
  const next: Theme = current === 'dark' ? 'light' : 'dark';
  storage.setItem(themeStorageKey, next);
  return next;
}

/** The colour theme this browser picked, by id (R80); until UI-7 it is kept per browser, like the dark/light switch. */
export const colourThemeKey = 'colourTheme';
/** The seeds of the colour theme shown last, applied before the API answers: no flash, and the sign-in page shows it too. */
export const shownColoursKey = 'colourThemeColours';

export type Seeds = Pick<ColourTheme, 'primary' | 'tertiary'>;

/**
 * The theme a browser shows (R80): its pick while that theme is enabled, otherwise the default theme;
 * `pickGone` says a pick no longer counts (disabled or deleted), so it can be forgotten.
 */
export function shownTheme(themes: ColourTheme[], picked: string | null): { theme: ColourTheme | undefined; pickGone: boolean } {
  const pick = themes.find(theme => theme.id === picked && theme.enabled);
  return {
    theme: pick ?? themes.find(theme => theme.default) ?? themes.find(theme => theme.enabled),
    pickGone: picked !== null && !pick,
  };
}

/** Sets every Material colour variable from the seeds; none removes them, so `styles.scss`'s Azure shows. */
export function applyColours(seeds: Seeds | null, style: CSSStyleDeclaration): void {
  const colours = seeds ? themeColours(seeds.primary, seeds.tertiary) : {};
  for (const name of colourVariables) {
    if (colours[name]) {
      style.setProperty(name, colours[name]);
    } else {
      style.removeProperty(name);
    }
  }
}

/** Applies the colours shown last (`shownColoursKey`); anything else saved there is ignored. */
export function applySavedColours(storage: Pick<Storage, 'getItem'>, style: CSSStyleDeclaration): void {
  const seeds = savedSeeds(storage.getItem(shownColoursKey));
  if (seeds) {
    applyColours(seeds, style);
  }
}

const hexColour = /^#[0-9a-f]{6}$/i;

function savedSeeds(saved: string | null): Seeds | null {
  try {
    const seeds = JSON.parse(saved ?? '');
    return hexColour.test(seeds?.primary) && hexColour.test(seeds?.tertiary) ? { primary: seeds.primary, tertiary: seeds.tertiary } : null;
  } catch {
    return null;
  }
}
