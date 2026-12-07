import { startTheme, switchTheme, themeStorageKey } from './theme';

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
