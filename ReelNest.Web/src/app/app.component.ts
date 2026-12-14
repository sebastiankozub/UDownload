import { Component, computed, inject } from '@angular/core';
import { Location } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, NavigationSkipped, Router } from '@angular/router';
import { catchError, filter, finalize, first, map, merge, of, switchMap } from 'rxjs';
import { BottomBar } from './bottom-bar';
import { DiskSpaceRefresh } from './disk-space-refresh';
import { formatFileSize, initial } from './formatting';
import { PAGE_LOAD } from './page-load';
import { ProfileList } from './profiles/profile-list';
import { ReelNestApiService } from './service/reelnest-api.service';
import { ScreenSize } from './screen-size';
import { isSignInPath, signInPath } from './sign-in/sign-in-return';
import { Theme, startTheme, switchTheme, themeStorageKey } from './theme';
import { ColourThemes } from './themes/colour-themes';
import { SearchDefaultsOnPages } from './video-search/search-defaults';

/** Zero bytes is a real figure here, not an unknown one. */
const size = (bytes: number) => bytes > 0 ? formatFileSize(bytes) : '0 B';

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  standalone: false,
  styleUrl: './app.component.css'
})
export class AppComponent {
  private readonly allPages = [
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
  /** Read once here; `/themes` reads them again after each change. The menu hides while they cannot be read. */
  readonly colourThemes = inject(ColourThemes);
  /** Puts the current profile's search defaults on the search pages as the profiles are read (R86). */
  private readonly searchDefaults = inject(SearchDefaultsOnPages);
  private readonly api = inject(ReelNestApiService);
  private readonly router = inject(Router);
  private readonly location = inject(Location);
  private readonly pageLoad = inject(PAGE_LOAD);

  private readonly pageChosen = this.router.events.pipe(
    filter(event => event instanceof NavigationEnd || event instanceof NavigationSkipped));

  /** On the sign-in page the top bar shows only the app name and the theme switch, and asks the API nothing. */
  // Before the first navigation the browser's address is the page, so a fresh load of the sign-in page shows no page links.
  readonly onSignInPage = toSignal(this.pageChosen.pipe(map(() => this.isSignInPage())),
    { initialValue: isSignInPath(this.location.path()) });

  /** Asked on every page chosen and when a page requests it; null when the API cannot tell. */
  readonly diskSpace = toSignal(merge(this.pageChosen, inject(DiskSpaceRefresh).requested).pipe(
    filter(() => !this.isSignInPage()),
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
      local: me.mode === 'local',
      /** Only an admin in `local` mode manages the family's users (R65). */
      managesUsers: me.mode === 'local' && me.admin,
      /** An admin manages the themes in every mode (R79). */
      managesThemes: me.admin,
      title: me.name + (me.admin ? ', admin' : '') + (me.mode === 'none' ? '; no sign-in in none mode' : ''),
    })),
    catchError(() => of(null))));

  /** The page links; Themes only for an admin (R79), Users only for an admin in `local` mode and last (R65). */
  readonly pages = computed(() => [
    ...this.allPages,
    ...(this.currentUser()?.managesThemes ? [{ path: '/themes', label: 'Themes' }] : []),
    ...(this.currentUser()?.managesUsers ? [{ path: '/users', label: 'Users' }] : []),
  ]);

  constructor(readonly bottomBar: BottomBar) {
    this.applyTheme();
    // Read once, on the first page that is not the sign-in page.
    this.pageChosen.pipe(filter(() => !this.isSignInPage()), first()).subscribe(() => {
      this.profiles.reload();
      this.colourThemes.reload();
    });
  }

  /** Signs out, then loads the sign-in page afresh (R64), also when the call fails: the next call would get 401 anyway. */
  signOut() {
    this.api.signOut().pipe(
      catchError(() => of(undefined)),
      finalize(() => this.pageLoad(this.location.prepareExternalUrl(signInPath))),
    ).subscribe();
  }

  private isSignInPage() {
    return isSignInPath(this.router.url);
  }

  switchTheme() {
    this.theme = switchTheme(this.theme, localStorage);
    this.applyTheme();
  }

  private applyTheme() {
    document.documentElement.style.colorScheme = this.theme;
  }
}
