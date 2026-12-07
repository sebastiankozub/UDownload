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
