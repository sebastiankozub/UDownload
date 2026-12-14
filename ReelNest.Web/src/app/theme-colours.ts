import { argbFromHex, Hct, hexFromArgb, TonalPalette } from '@material/material-color-utilities';

/** The tonal palettes of a colour theme; secondary and neutrals take the primary seed's hue. */
type Palettes = Record<'primary' | 'secondary' | 'tertiary' | 'neutral' | 'neutralVariant' | 'error', TonalPalette>;

/**
 * Each Material colour role: its palette and its tone in the light and the dark variant,
 * as `mat.theme` maps them (Angular Material 19, `color-scheme: light dark`).
 */
const roles: [string, keyof Palettes, number, number][] = [
  ...(['primary', 'secondary', 'tertiary', 'error'] as const).flatMap(palette => [
    [palette, palette, 40, 80],
    [`on-${palette}`, palette, 100, 20],
    [`${palette}-container`, palette, 90, 30],
    [`on-${palette}-container`, palette, 30, 90],
  ] as [string, keyof Palettes, number, number][]),
  ...(['primary', 'secondary', 'tertiary'] as const).flatMap(palette => [
    [`${palette}-fixed`, palette, 90, 90],
    [`${palette}-fixed-dim`, palette, 80, 80],
    [`on-${palette}-fixed`, palette, 10, 10],
    [`on-${palette}-fixed-variant`, palette, 30, 30],
  ] as [string, keyof Palettes, number, number][]),
  ['inverse-primary', 'primary', 80, 40],
  ['surface-tint', 'primary', 40, 80],
  ['background', 'neutral', 98, 6],
  ['on-background', 'neutral', 10, 90],
  ['surface', 'neutral', 98, 6],
  ['on-surface', 'neutral', 10, 90],
  ['surface-dim', 'neutral', 87, 6],
  ['surface-bright', 'neutral', 98, 24],
  ['surface-container-lowest', 'neutral', 100, 4],
  ['surface-container-low', 'neutral', 96, 10],
  ['surface-container', 'neutral', 94, 12],
  ['surface-container-high', 'neutral', 92, 17],
  ['surface-container-highest', 'neutral', 90, 22],
  ['inverse-surface', 'neutral', 20, 90],
  ['inverse-on-surface', 'neutral', 95, 20],
  ['shadow', 'neutral', 0, 0],
  ['scrim', 'neutral', 0, 0],
  ['surface-variant', 'neutralVariant', 90, 30],
  ['on-surface-variant', 'neutralVariant', 30, 90],
  ['outline', 'neutralVariant', 50, 60],
  ['outline-variant', 'neutralVariant', 80, 30],
];

/** Every `--mat-sys-*` colour variable as `light-dark(light, dark)`, so the dark/light switch keeps working. */
export const colourVariables = roles.map(([role]) => `--mat-sys-${role}`).sort();

/**
 * The colour variables of a theme from its two seed colours (`#rrggbb`, R76): the same palettes Material's own
 * use (the seed's colour for primary and tertiary; the primary's hue with chroma 16 for secondary, 4 and 8 for the neutrals).
 */
export function themeColours(primary: string, tertiary: string): Record<string, string> {
  const seed = argbFromHex(primary);
  const hue = Hct.fromInt(seed).hue;
  const palettes: Palettes = {
    primary: TonalPalette.fromInt(seed),
    secondary: TonalPalette.fromHueAndChroma(hue, 16),
    tertiary: TonalPalette.fromInt(argbFromHex(tertiary)),
    neutral: TonalPalette.fromHueAndChroma(hue, 4),
    neutralVariant: TonalPalette.fromHueAndChroma(hue, 8),
    error: TonalPalette.fromHueAndChroma(25, 84),
  };
  const tone = (palette: keyof Palettes, value: number) => hexFromArgb(palettes[palette].tone(value));
  return Object.fromEntries(roles
    .map(([role, palette, light, dark]) =>
      [`--mat-sys-${role}`, `light-dark(${tone(palette, light)}, ${tone(palette, dark)})`] as const)
    .sort(([a], [b]) => a.localeCompare(b)));
}
