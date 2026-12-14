import { ColourTheme } from './service/reelnest-api.service';
import { applyColours, applySavedColours, shownColoursKey, shownTheme, startTheme, switchTheme, themeStorageKey } from './theme';
import { colourVariables, themeColours } from './theme-colours';

describe('theme', () => {
  it('follows the system without a saved choice', () => {
    expect(startTheme(null, true)).toBe('dark');
    expect(startTheme(null, false)).toBe('light');
  });

  it('saved choice wins', () => {
    expect(startTheme('light', true)).toBe('light');
    expect(startTheme('dark', false)).toBe('dark');
  });

  it('unknown saved value is ignored', () => {
    expect(startTheme('purple', true)).toBe('dark');
    expect(startTheme('', false)).toBe('light');
  });

  it('switching saves the choice', () => {
    const saved = new Map<string, string>();
    const storage = { setItem: (key: string, value: string) => saved.set(key, value) };

    expect(switchTheme('dark', storage)).toBe('light');
    expect(saved.get(themeStorageKey)).toBe('light');
    expect(switchTheme('light', storage)).toBe('dark');
    expect(saved.get(themeStorageKey)).toBe('dark');
  });
});

describe('colour theme (R80)', () => {
  const theme = (id: string, primary: string, more: Partial<ColourTheme> = {}): ColourTheme =>
    ({ id, name: id, primary, tertiary: '#0000ff', builtIn: true, enabled: true, default: false, ...more });
  const themes = [
    theme('azure', '#0080ff'),
    theme('green', '#00ff00', { default: true }),
    theme('rose', '#ff0080'),
    theme('violet', '#8000ff', { enabled: false }),
  ];

  it('shows the theme the browser picked while it is enabled', () => {
    expect(shownTheme(themes, 'rose')).toEqual({ theme: themes[2], pickGone: false });
  });

  it('shows the default without a pick', () => {
    expect(shownTheme(themes, null)).toEqual({ theme: themes[1], pickGone: false });
  });

  it('example 11: shows the default for a pick that is disabled or gone, and says the pick is gone', () => {
    expect(shownTheme(themes, 'violet')).toEqual({ theme: themes[1], pickGone: true });
    expect(shownTheme(themes, 'deleted-own-theme')).toEqual({ theme: themes[1], pickGone: true });
  });

  it('sets every colour variable, and removes them all for none', () => {
    const style = document.createElement('div').style;

    applyColours({ primary: '#ff0080', tertiary: '#ff0000' }, style);

    const rose = themeColours('#ff0080', '#ff0000');
    expect(colourVariables.map(name => style.getPropertyValue(name))).toEqual(colourVariables.map(name => rose[name]));
    applyColours(null, style);
    expect(colourVariables.map(name => style.getPropertyValue(name)).filter(value => value)).toEqual([]);
  });

  it('applies the colours shown last before the API answers, and ignores anything else saved', () => {
    const style = document.createElement('div').style;
    const saved = (value: string | null) => ({ getItem: (key: string) => key === shownColoursKey ? value : null });

    applySavedColours(saved(JSON.stringify({ primary: '#ff0080', tertiary: '#ff0000' })), style);
    expect(style.getPropertyValue('--mat-sys-primary')).toBe(themeColours('#ff0080', '#ff0000')['--mat-sys-primary']);

    for (const garbage of [null, '', '{', '{"primary":"red","tertiary":"#ff0000"}', '[]']) {
      const plain = document.createElement('div').style;
      applySavedColours(saved(garbage), plain);
      expect(plain.getPropertyValue('--mat-sys-primary')).withContext(String(garbage)).toBe('');
    }
  });
});
