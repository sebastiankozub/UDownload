import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ColourTheme, Profile } from '../service/reelnest-api.service';
import { ProfileList } from '../profiles/profile-list';
import { applyColours, colourThemeKey, shownColoursKey } from '../theme';
import { ColourThemes } from './colour-themes';

describe('ColourThemes', () => {
  const theme = (id: string, primary: string, more: Partial<ColourTheme> = {}): ColourTheme =>
    ({ id, name: id, primary, tertiary: '#ff0000', builtIn: true, enabled: true, default: false, ...more });
  const themes = [
    theme('azure', '#0080ff'),
    theme('green', '#00ff00', { default: true }),
    theme('rose', '#ff0080'),
    theme('violet', '#8000ff', { enabled: false }),
  ];
  const home = (themeId: string | null): Profile[] => [{ id: 'a', name: 'Home', current: true, themeId }];

  let http: HttpTestingController;
  let colourThemes: ColourThemes;
  let profiles: ProfileList;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    colourThemes = TestBed.inject(ColourThemes);
    profiles = TestBed.inject(ProfileList);
  });

  afterEach(() => {
    localStorage.removeItem(colourThemeKey);
    localStorage.removeItem(shownColoursKey);
    applyColours(null, document.documentElement.style);
  });

  /** Both lists read, as the app does on its first page. */
  function start(profileList: Profile[]) {
    colourThemes.reload();
    profiles.reload();
    http.expectOne(request => request.url.endsWith('/Themes')).flush(themes);
    http.expectOne(request => request.method === 'GET' && request.url.endsWith('/Profiles')).flush(profileList);
    TestBed.flushEffects();
  }

  const themePuts = () => http.match(request => request.method === 'PUT' && request.url.endsWith('/theme'));

  describe('UI-7 example 8: a pick this browser kept before UI-7 (R82)', () => {
    it('is saved onto a current profile without a theme, then forgotten', () => {
      localStorage.setItem(colourThemeKey, 'rose');

      start(home(null));

      const put = http.expectOne(request => request.method === 'PUT' && request.url.endsWith('/Profiles/a/theme'));
      expect(put.request.body).toEqual({ themeId: 'rose' });
      expect(localStorage.getItem(colourThemeKey)).toBeNull();
      put.flush(home('rose')[0]);
      http.expectOne(request => request.method === 'GET' && request.url.endsWith('/Profiles')).flush(home('rose'));
      TestBed.flushEffects();
      expect(colourThemes.shown()).toBe('rose');
    });

    it('is forgotten when the profile has a theme already, which shows', () => {
      localStorage.setItem(colourThemeKey, 'rose');

      start(home('azure'));

      expect(themePuts().length).toBe(0);
      expect(localStorage.getItem(colourThemeKey)).toBeNull();
      expect(colourThemes.shown()).toBe('azure');
    });

    it('is forgotten when it names a disabled theme, and the default shows', () => {
      localStorage.setItem(colourThemeKey, 'violet');

      start(home(null));

      expect(themePuts().length).toBe(0);
      expect(localStorage.getItem(colourThemeKey)).toBeNull();
      expect(colourThemes.shown()).toBe('green');
    });
  });
});
