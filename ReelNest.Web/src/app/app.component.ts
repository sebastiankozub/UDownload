import { Component, computed, inject, signal } from '@angular/core';
import { Location } from '@angular/common';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { NavigationEnd, NavigationSkipped, Router } from '@angular/router';
import { Subject, catchError, filter, finalize, first, map, merge, of, shareReplay, switchMap, tap } from 'rxjs';
import { BottomBar } from './bottom-bar';
import { ConfirmClearQueueDialogComponent } from './confirm-clear-queue-dialog.component';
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

  /** The moments the top bar reads its counts: a page chosen, a page asking for it; never on the sign-in page. */
  private readonly countsRead = merge(this.pageChosen, inject(DiskSpaceRefresh).requested).pipe(
    filter(() => !this.isSignInPage()));

  /** Asked once and shared; null when the API cannot tell. */
  private readonly me = this.api.getMe().pipe(
    catchError(() => of(null)),
    shareReplay(1));

  /** For an admin only: how many downloads wait, read with the disk space and after a clear (R98); null until read or when unknown. */
  readonly waitingDownloads = signal<number | null>(null);
  private readonly waitingRead = new Subject<void>();
  private readonly dialog = inject(MatDialog);

  /** Asked on every page chosen and when a page requests it; null when the API cannot tell. */
  readonly diskSpace = toSignal(this.countsRead.pipe(
    switchMap(() => this.api.getDiskSpace().pipe(
      map(({ totalBytes, freeBytes }) => ({
        text: `${size(freeBytes)} free of ${size(totalBytes)}`,
        used: `${size(totalBytes - freeBytes)} used`,
      })),
      catchError(() => of(null))))));

  /** Asked once; null when the API cannot tell, and the page works without it. */
  readonly currentUser = toSignal(this.me.pipe(
    map(me => me && ({
      name: me.name,
      local: me.mode === 'local',
      /** Only an admin in `local` mode manages the family's users (R65). */
      managesUsers: me.mode === 'local' && me.admin,
      /** An admin manages the themes in every mode (R79). */
      managesThemes: me.admin,
      title: me.name + (me.admin ? ', admin' : '') + (me.mode === 'none' ? '; no sign-in in none mode' : ''),
    }))));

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
    // A member's top bar never reads the jobs: only an admin clears the queue (R98).
    merge(this.countsRead, this.waitingRead).pipe(
      switchMap(() => this.me.pipe(
        switchMap(me => me?.admin ? this.readWaiting() : of(null)))),
      takeUntilDestroyed(),
    ).subscribe(waiting => this.waitingDownloads.set(waiting));
  }

  clearQueueTitle() {
    return this.waitingDownloads() ? 'Drop the waiting downloads; the one downloading now finishes' : 'No download waits';
  }

  /** Reads the waiting count afresh; drops the waiting downloads only after the admin confirms (R98). */
  clearQueue() {
    this.readWaiting().pipe(
      tap(waiting => this.waitingDownloads.set(waiting)),
      filter(waiting => !!waiting),
      switchMap(waiting => this.dialog.open(ConfirmClearQueueDialogComponent, { data: waiting, width: '420px' }).afterClosed()),
      filter(confirmed => confirmed === true),
      switchMap(() => this.api.clearDownloadQueue().pipe(catchError(() => of(null)))),
    ).subscribe(() => this.waitingRead.next());
  }

  private readWaiting() {
    return this.api.getDownloads().pipe(
      map(jobs => jobs.filter(job => job.state === 'queued').length),
      catchError(() => of(null)));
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
