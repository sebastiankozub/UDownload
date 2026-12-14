import { themeColours } from './theme-colours';

/** What `mat.theme` builds today from `mat.$azure-palette` and `mat.$blue-palette` (styles.scss), copied from the built CSS. */
const azureFromMaterial: Record<string, string> = {
  '--mat-sys-background': 'light-dark(#faf9fd, #121316)',
  '--mat-sys-error-container': 'light-dark(#ffdad6, #93000a)',
  '--mat-sys-error': 'light-dark(#ba1a1a, #ffb4ab)',
  '--mat-sys-inverse-on-surface': 'light-dark(#f2f0f4, #2f3033)',
  '--mat-sys-inverse-primary': 'light-dark(#abc7ff, #005cbb)',
  '--mat-sys-inverse-surface': 'light-dark(#2f3033, #e3e2e6)',
  '--mat-sys-on-background': 'light-dark(#1a1b1f, #e3e2e6)',
  '--mat-sys-on-error-container': 'light-dark(#93000a, #ffdad6)',
  '--mat-sys-on-error': 'light-dark(#ffffff, #690005)',
  '--mat-sys-on-primary-container': 'light-dark(#00458f, #d7e3ff)',
  '--mat-sys-on-primary-fixed-variant': 'light-dark(#00458f, #00458f)',
  '--mat-sys-on-primary-fixed': 'light-dark(#001b3f, #001b3f)',
  '--mat-sys-on-primary': 'light-dark(#ffffff, #002f65)',
  '--mat-sys-on-secondary-container': 'light-dark(#3e4759, #dae2f9)',
  '--mat-sys-on-secondary-fixed-variant': 'light-dark(#3e4759, #3e4759)',
  '--mat-sys-on-secondary-fixed': 'light-dark(#131c2b, #131c2b)',
  '--mat-sys-on-secondary': 'light-dark(#ffffff, #283041)',
  '--mat-sys-on-surface-variant': 'light-dark(#44474e, #e0e2ec)',
  '--mat-sys-on-surface': 'light-dark(#1a1b1f, #e3e2e6)',
  '--mat-sys-on-tertiary-container': 'light-dark(#0000ef, #e0e0ff)',
  '--mat-sys-on-tertiary-fixed-variant': 'light-dark(#0000ef, #0000ef)',
  '--mat-sys-on-tertiary-fixed': 'light-dark(#00006e, #00006e)',
  '--mat-sys-on-tertiary': 'light-dark(#ffffff, #0001ac)',
  '--mat-sys-outline-variant': 'light-dark(#c4c6d0, #44474e)',
  '--mat-sys-outline': 'light-dark(#74777f, #8e9099)',
  '--mat-sys-primary-container': 'light-dark(#d7e3ff, #00458f)',
  '--mat-sys-primary-fixed-dim': 'light-dark(#abc7ff, #abc7ff)',
  '--mat-sys-primary-fixed': 'light-dark(#d7e3ff, #d7e3ff)',
  '--mat-sys-primary': 'light-dark(#005cbb, #abc7ff)',
  '--mat-sys-scrim': 'light-dark(#000000, #000000)',
  '--mat-sys-secondary-container': 'light-dark(#dae2f9, #3e4759)',
  '--mat-sys-secondary-fixed-dim': 'light-dark(#bec6dc, #bec6dc)',
  '--mat-sys-secondary-fixed': 'light-dark(#dae2f9, #dae2f9)',
  '--mat-sys-secondary': 'light-dark(#565e71, #bec6dc)',
  '--mat-sys-shadow': 'light-dark(#000000, #000000)',
  '--mat-sys-surface-bright': 'light-dark(#faf9fd, #38393c)',
  '--mat-sys-surface-container-high': 'light-dark(#e9e7eb, #292a2c)',
  '--mat-sys-surface-container-highest': 'light-dark(#e3e2e6, #343537)',
  '--mat-sys-surface-container-low': 'light-dark(#f4f3f6, #1a1b1f)',
  '--mat-sys-surface-container-lowest': 'light-dark(#ffffff, #0d0e11)',
  '--mat-sys-surface-container': 'light-dark(#efedf0, #1f2022)',
  '--mat-sys-surface-dim': 'light-dark(#dbd9dd, #121316)',
  '--mat-sys-surface-tint': 'light-dark(#005cbb, #abc7ff)',
  '--mat-sys-surface-variant': 'light-dark(#e0e2ec, #44474e)',
  '--mat-sys-surface': 'light-dark(#faf9fd, #121316)',
  '--mat-sys-tertiary-container': 'light-dark(#e0e0ff, #0000ef)',
  '--mat-sys-tertiary-fixed-dim': 'light-dark(#bec2ff, #bec2ff)',
  '--mat-sys-tertiary-fixed': 'light-dark(#e0e0ff, #e0e0ff)',
  '--mat-sys-tertiary': 'light-dark(#343dff, #bec2ff)',
};

/** The largest difference of one colour channel between two `light-dark(#rrggbb, #rrggbb)` values. */
function channelsApart(a: string, b: string): number {
  const channels = (value: string) => [...value.matchAll(/#([0-9a-f]{6})/g)]
    .flatMap(([, hex]) => [0, 2, 4].map(at => parseInt(hex.slice(at, at + 2), 16)));
  const [left, right] = [channels(a), channels(b)];
  return left.length === 6 && right.length === 6 ? Math.max(...left.map((channel, i) => Math.abs(channel - right[i]))) : Infinity;
}

describe('themeColours', () => {
  it('builds every Material colour role from the two seeds, as mat.theme does for Azure', () => {
    const azure = themeColours('#0080ff', '#0000ff');

    expect(Object.keys(azure).sort()).toEqual(Object.keys(azureFromMaterial).sort());
    // Material's prebuilt palettes were computed by an older colour library: a few in-between neutral tones
    // (the surface containers) differ by one step in one channel. Nobody sees that.
    for (const [role, value] of Object.entries(azureFromMaterial)) {
      expect(channelsApart(azure[role], value)).withContext(role).toBeLessThanOrEqual(1);
    }
    for (const role of ['primary', 'on-primary', 'primary-container', 'on-primary-container', 'tertiary', 'on-tertiary', 'tertiary-container', 'on-tertiary-container']) {
      expect(azure[`--mat-sys-${role}`]).withContext(role).toEqual(azureFromMaterial[`--mat-sys-${role}`]);
    }
  });

  it('gives another theme its own primary and tertiary', () => {
    const rose = themeColours('#ff0080', '#ff0000');

    expect(rose['--mat-sys-primary']).not.toEqual(azureFromMaterial['--mat-sys-primary']);
    expect(rose['--mat-sys-tertiary']).not.toEqual(azureFromMaterial['--mat-sys-tertiary']);
    expect(rose['--mat-sys-error']).toEqual(azureFromMaterial['--mat-sys-error']);
    expect(Object.keys(rose).sort()).toEqual(Object.keys(azureFromMaterial).sort());
  });
});
