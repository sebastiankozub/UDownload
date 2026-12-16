import { Injectable, computed, inject, signal } from '@angular/core';
import { Subscription, finalize } from 'rxjs';
import { LibraryGrouping, Profile, ProfileDefaults, SearchDefaults, ReelNestApiService } from '../service/reelnest-api.service';

/**
 * The current user's profiles as the API last answered, shared by the top bar and `/profiles`:
 * after every change the list is read again, so the current profile shown is the API's (R49).
 */
@Injectable({ providedIn: 'root' })
export class ProfileList {
  private readonly api = inject(ReelNestApiService);
  private reading?: Subscription;

  /** Null until the first answer; kept when a later read fails. */
  readonly profiles = signal<Profile[] | null>(null);
  readonly current = computed(() => this.profiles()?.find(profile => profile.current) ?? null);
  readonly loading = signal(false);
  /** Why the last read failed; null after a successful one. */
  readonly error = signal<string | null>(null);

  /** Switches to another profile, then reads the list again whatever the answer (R49), so what shows is the API's. */
  switchTo(profile: Profile): void {
    if (profile.current) {
      return;
    }

    this.api.switchProfile(profile.id).pipe(finalize(() => this.reload())).subscribe({
      error: error => console.error('Failed to switch profile:', error),
    });
  }

  /** Sets a profile's theme (null: the default), then reads the list again whatever the answer (R49, R81); `refused` hears a failure. */
  setTheme(profileId: string, themeId: string | null, refused?: (error: unknown) => void): void {
    this.api.setProfileTheme(profileId, themeId).pipe(finalize(() => this.reload())).subscribe({
      error: error => {
        console.error('Failed to set the profile theme:', error);
        refused?.(error);
      },
    });
  }

  /** Sets a profile's download defaults, then reads the list again whatever the answer (R49, R83); `refused` hears a failure. */
  setDefaults(profileId: string, defaults: ProfileDefaults, refused?: (error: unknown) => void): void {
    this.api.setProfileDefaults(profileId, defaults).pipe(finalize(() => this.reload())).subscribe({
      error: error => {
        console.error('Failed to set the profile defaults:', error);
        refused?.(error);
      },
    });
  }

  /** Sets a profile's search defaults, then reads the list again whatever the answer (R49, R85); `refused` hears a failure. */
  setSearchDefaults(profileId: string, defaults: SearchDefaults, refused?: (error: unknown) => void): void {
    this.api.setProfileSearchDefaults(profileId, defaults).pipe(finalize(() => this.reload())).subscribe({
      error: error => {
        console.error('Failed to set the profile search defaults:', error);
        refused?.(error);
      },
    });
  }

  /** Sets a profile's library grouping, then reads the list again whatever the answer (R49, R92); `refused` hears a failure. */
  setLibraryGrouping(profileId: string, grouping: LibraryGrouping, refused?: (error: unknown) => void): void {
    this.api.setProfileLibraryGrouping(profileId, grouping).pipe(finalize(() => this.reload())).subscribe({
      error: error => {
        console.error('Failed to set the library grouping:', error);
        refused?.(error);
      },
    });
  }

  /** Reads the list again; a read still running is dropped for this one. */
  reload(): void {
    this.reading?.unsubscribe();
    this.loading.set(true);
    this.reading = this.api.getProfiles().subscribe({
      next: profiles => {
        this.profiles.set(profiles);
        this.error.set(null);
        this.loading.set(false);
      },
      error: error => {
        console.error('Failed to load the profiles:', error);
        this.error.set(error?.error?.detail ?? 'Could not load the profiles.');
        this.loading.set(false);
      },
    });
  }
}
