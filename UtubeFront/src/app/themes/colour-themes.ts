import { Injectable, computed, inject, signal } from '@angular/core';
import { Subscription, finalize } from 'rxjs';
import { ColourTheme, UtubeApiService } from '../service/utube.service';
import { applyColours, colourThemeKey, shownColoursKey, shownTheme } from '../theme';

/**
 * The install's colour themes as the API last answered, shared by the top bar's theme menu and `/themes`,
 * and the one this browser shows (R80). A pick stays in the browser; the API is never told.
 */
@Injectable({ providedIn: 'root' })
export class ColourThemes {
  private readonly api = inject(UtubeApiService);
  private reading?: Subscription;

  /** Null until the first answer; kept when a later read fails. */
  readonly themes = signal<ColourTheme[] | null>(null);
  readonly enabled = computed(() => (this.themes() ?? []).filter(theme => theme.enabled));
  /** The id of the theme shown now. */
  readonly shown = signal<string | null>(null);
  readonly shownTheme = computed(() => this.themes()?.find(theme => theme.id === this.shown()) ?? null);
  readonly loading = signal(false);
  /** True when the last read failed; false after a successful one. */
  readonly failed = signal(false);

  /** Reads the themes again and shows the right one; a read still running is dropped for this one. */
  reload(): void {
    this.reading?.unsubscribe();
    this.loading.set(true);
    this.reading = this.api.getThemes().pipe(finalize(() => this.loading.set(false))).subscribe({
      next: themes => {
        this.themes.set(themes);
        this.failed.set(false);
        this.show();
      },
      error: error => {
        console.error('Failed to load the themes:', error);
        this.failed.set(true);
      },
    });
  }

  /** Keeps the pick in this browser and shows it. */
  pick(theme: ColourTheme): void {
    localStorage.setItem(colourThemeKey, theme.id);
    this.show();
  }

  private show(): void {
    const { theme, pickGone } = shownTheme(this.themes() ?? [], localStorage.getItem(colourThemeKey));
    if (pickGone) {
      localStorage.removeItem(colourThemeKey);
    }
    if (!theme) {
      return;
    }

    this.shown.set(theme.id);
    applyColours(theme, document.documentElement.style);
    localStorage.setItem(shownColoursKey, JSON.stringify({ primary: theme.primary, tertiary: theme.tertiary }));
  }
}
