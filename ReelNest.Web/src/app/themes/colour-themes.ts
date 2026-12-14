import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { Subscription, finalize } from 'rxjs';
import { ProfileList } from '../profiles/profile-list';
import { ColourTheme, ReelNestApiService } from '../service/reelnest-api.service';
import { applyColours, colourThemeKey, shownColoursKey, shownTheme } from '../theme';

/**
 * The install's colour themes as the API last answered, shared by the top bar's theme menu, `/themes` and `/profiles`,
 * and the one shown: the current profile's while it is enabled, otherwise the default theme (R80).
 */
@Injectable({ providedIn: 'root' })
export class ColourThemes {
  private readonly api = inject(ReelNestApiService);
  private readonly profiles = inject(ProfileList);
  private reading?: Subscription;
  private pickChecked = false;

  /** Null until the first answer; kept when a later read fails. */
  readonly themes = signal<ColourTheme[] | null>(null);
  readonly enabled = computed(() => (this.themes() ?? []).filter(theme => theme.enabled));
  /** The theme shown now; null until both the themes and the profiles are read, and the colours shown last stay. */
  readonly shownTheme = computed(() => {
    const themes = this.themes();
    const current = this.profiles.current();
    return themes && current ? shownTheme(themes, current.themeId ?? null).theme ?? null : null;
  });
  /** The id of the theme shown now. */
  readonly shown = computed(() => this.shownTheme()?.id ?? null);
  readonly loading = signal(false);
  /** True when the last read failed; false after a successful one. */
  readonly failed = signal(false);

  constructor() {
    effect(() => {
      const theme = this.shownTheme();
      if (theme) {
        applyColours(theme, document.documentElement.style);
        localStorage.setItem(shownColoursKey, JSON.stringify({ primary: theme.primary, tertiary: theme.tertiary }));
      }
    });
    effect(() => {
      const themes = this.themes();
      const current = this.profiles.current();
      if (themes && current && !this.pickChecked) {
        this.pickChecked = true;
        untracked(() => this.adoptBrowserPick(themes, current.id, current.themeId ?? null));
      }
    });
  }

  /** Reads the themes again; a read still running is dropped for this one. */
  reload(): void {
    this.reading?.unsubscribe();
    this.loading.set(true);
    this.reading = this.api.getThemes().pipe(finalize(() => this.loading.set(false))).subscribe({
      next: themes => {
        this.themes.set(themes);
        this.failed.set(false);
      },
      error: error => {
        console.error('Failed to load the themes:', error);
        this.failed.set(true);
      },
    });
  }

  /** Sets the current profile's theme; it shows once the profiles are read again. The theme shown already sends nothing, so a profile following the default keeps doing so. */
  pick(theme: ColourTheme): void {
    const current = this.profiles.current();
    if (current && theme.id !== this.shown()) {
      this.profiles.setTheme(current.id, theme.id);
    }
  }

  /** A pick this browser kept before UI-7 goes onto a current profile without a theme, if enabled; then it is forgotten (R82). */
  private adoptBrowserPick(themes: ColourTheme[], profileId: string, profileThemeId: string | null): void {
    const picked = localStorage.getItem(colourThemeKey);
    if (picked === null) {
      return;
    }

    localStorage.removeItem(colourThemeKey);
    if (profileThemeId === null && !shownTheme(themes, picked).pickGone) {
      this.profiles.setTheme(profileId, picked);
    }
  }
}
