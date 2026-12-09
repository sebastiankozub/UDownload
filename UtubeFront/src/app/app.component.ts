import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, NavigationSkipped, Router } from '@angular/router';
import { catchError, filter, map, merge, of, switchMap } from 'rxjs';
import { BottomBar } from './bottom-bar';
import { DiskSpaceRefresh } from './disk-space-refresh';
import { formatFileSize, initial } from './formatting';
import { ProfileList } from './profiles/profile-list';
import { UtubeApiService } from './service/utube.service';
import { ScreenSize } from './screen-size';
import { Theme, startTheme, switchTheme, themeStorageKey } from './theme';

/** Zero bytes is a real figure here, not an unknown one. */
const size = (bytes: number) => bytes > 0 ? formatFileSize(bytes) : '0 B';

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  standalone: false,
  styleUrl: './app.component.css'
})
export class AppComponent {
  readonly pages = [
    { path: '/', label: 'Home' },
    { path: '/video-search', label: 'Video search' },
    { path: '/playlist-search', label: 'Playlist search' },
    { path: '/channel-search', label: 'Channel search' },
    { path: '/paste-url', label: 'Paste URL' },
    { path: '/file-quality-picker', label: 'Formats' },
    { path: '/downloads', label: 'Downloaded files' },
    { path: '/video-display', label: 'Player' },
  ];

  theme: Theme = startTheme(
    localStorage.getItem(themeStorageKey),
    window.matchMedia('(prefers-color-scheme: dark)').matches);

  readonly screen = inject(ScreenSize);
  readonly initial = initial;
  /** What the profile button shows while there is no current profile. */
  readonly profileFallback = { name: 'Profiles' };
  /** Read once here; `/profiles` reads it again after each change (R49). Hidden when the read fails. */
  readonly profiles = inject(ProfileList);
  private readonly api = inject(UtubeApiService);

  /** Asked on every page chosen and when a page requests it; null when the API cannot tell. */
  readonly diskSpace = toSignal(merge(
    inject(Router).events.pipe(
      filter(event => event instanceof NavigationEnd || event instanceof NavigationSkipped)),
    inject(DiskSpaceRefresh).requested,
  ).pipe(
    switchMap(() => this.api.getDiskSpace().pipe(
      map(({ totalBytes, freeBytes }) => ({
        text: `${size(freeBytes)} free of ${size(totalBytes)}`,
        used: `${size(totalBytes - freeBytes)} used`,
      })),
      catchError(() => of(null))))));

  /** Asked once; null when the API cannot tell, and the page works without it. */
  readonly currentUser = toSignal(this.api.getMe().pipe(
    map(me => ({
      name: me.name,
      title: me.name + (me.admin ? ', admin' : '') + (me.mode === 'none' ? '; no sign-in in none mode' : ''),
    })),
    catchError(() => of(null))));

  constructor(readonly bottomBar: BottomBar) {
    this.applyTheme();
    this.profiles.reload();
  }

  switchTheme() {
    this.theme = switchTheme(this.theme, localStorage);
    this.applyTheme();
  }

  private applyTheme() {
    document.documentElement.style.colorScheme = this.theme;
  }
}
