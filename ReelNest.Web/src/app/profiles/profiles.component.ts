import { Component, ElementRef, OnDestroy, OnInit, ViewChild, computed, inject } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { MatDialog } from '@angular/material/dialog';
import { finalize } from 'rxjs';
import { BottomBar } from '../bottom-bar';
import { DownloadKind, maxHeights, PreferredContainer, Profile, ProfileDefaults, SearchDefaults, ReelNestApiService } from '../service/reelnest-api.service';
import { firstDirection, SortDirection, SortKey } from '../video-list/search-sort';
import { featureChoices, lengthChoices, orderChoices, uploadedChoices } from '../video-search/filter-choices';
import { ConfirmDeleteProfileDialogComponent } from './confirm-delete-profile-dialog.component';
import { ProfileList } from './profile-list';
import { ColourThemes } from '../themes/colour-themes';
import { refusal } from '../refusal';

/** `/profiles`: the current user's profiles, to add, rename, delete and give a theme, download defaults and search defaults; the list is the API's (R49). */
@Component({
  selector: 'app-profiles',
  standalone: false,
  templateUrl: './profiles.component.html',
  styleUrl: './profiles.component.css'
})
export class ProfilesComponent implements OnInit, OnDestroy {
  /** The profile count and Retry, shown in the bottom bar. */
  @ViewChild(CdkPortal, { static: true }) private bottomBarContent!: CdkPortal;

  private readonly bottomBar = inject(BottomBar);
  private readonly api = inject(ReelNestApiService);
  private readonly dialog = inject(MatDialog);
  readonly list = inject(ProfileList);
  readonly colourThemes = inject(ColourThemes);
  readonly maxHeights = maxHeights;
  /** The choices of the video search filters, the same as on that page (R85). */
  readonly uploadedChoices = uploadedChoices;
  readonly lengthChoices = lengthChoices;
  readonly orderChoices = orderChoices;
  readonly featureChoices = featureChoices;
  /** The video lists' sort: a key and a direction in one choice, `key:direction` ("" is relevance). */
  readonly sortChoices = [
    { value: '', label: 'Relevance' },
    { value: 'views:desc', label: 'Most viewed first' }, { value: 'views:asc', label: 'Fewest views first' },
    { value: 'date:desc', label: 'Newest first' }, { value: 'date:asc', label: 'Oldest first' },
    { value: 'duration:desc', label: 'Longest first' }, { value: 'duration:asc', label: 'Shortest first' },
    { value: 'title:asc', label: 'Title A-Z' }, { value: 'title:desc', label: 'Title Z-A' },
  ];

  /** The user's only profile cannot be deleted (R45). */
  readonly onlyOne = computed(() => (this.list.profiles()?.length ?? 0) <= 1);

  readonly statusMessage = computed(() => {
    const profiles = this.list.profiles();
    if (this.list.error()) {
      return 'Could not load the profiles.';
    }
    if (!profiles) {
      return 'Loading profiles...';
    }
    return profiles.length === 1 ? '1 profile' : `${profiles.length} profiles`;
  });

  /** The name typed for a new profile; kept when the API refuses it. */
  newName = '';
  adding = false;
  /** Why the API refused the last new name (R44). */
  addError: string | null = null;

  /** Why the last rename or delete of a profile failed outside its field, e.g. it was deleted in another tab. */
  actionError: string | null = null;
  /** Ids with a delete in flight. */
  readonly deleting = new Set<string>();

  /** The profile whose row shows the rename field; one at a time. */
  renamingId: string | null = null;
  renameName = '';
  saving = false;
  /** Why the API refused the last rename (R44); shown in that row. */
  renameError: string | null = null;

  /** The rename field takes the focus when it appears, after this render (focus changes the field's look). */
  @ViewChild('renameField') private set renameField(field: ElementRef<HTMLInputElement> | undefined) {
    if (field) {
      setTimeout(() => field.nativeElement.focus());
    }
  }

  ngOnInit(): void {
    this.bottomBar.show(this.bottomBarContent);
    this.list.reload();
    this.colourThemes.reload();
  }

  ngOnDestroy(): void {
    this.bottomBar.clear(this.bottomBarContent);
  }

  /** Sends the trimmed name; the API checks it (R44), the list is read again either way (R49). */
  add(): void {
    const name = this.newName.trim();
    if (!name || this.adding) {
      return;
    }

    this.adding = true;
    this.addError = null;
    this.api.addProfile(name).pipe(
      finalize(() => {
        this.adding = false;
        this.list.reload();
      })
    ).subscribe({
      next: () => {
        // Text typed while the request was in flight is the next name, not this one.
        if (this.newName.trim() === name) {
          this.newName = '';
        }
      },
      error: error => this.addError = refusal(error, 'Could not add the profile.'),
    });
  }

  startRename(profile: Profile): void {
    this.renamingId = profile.id;
    this.renameName = profile.name;
    this.renameError = null;
  }

  cancelRename(): void {
    this.renamingId = null;
    this.renameError = null;
  }

  /** Closes this profile's field; another row's field, opened while this one saved, stays. */
  private closeRename(profile: Profile): void {
    if (this.renamingId === profile.id) {
      this.renamingId = null;
    }
  }

  /** Sends the new name; a refused one keeps the field open with the reason; the list is read again either way (R49). */
  rename(profile: Profile): void {
    const name = this.renameName.trim();
    if (!name || this.saving) {
      return;
    }

    this.saving = true;
    this.renameError = null;
    this.actionError = null;
    this.api.renameProfile(profile.id, name).pipe(
      finalize(() => {
        this.saving = false;
        this.list.reload();
      })
    ).subscribe({
      next: () => this.closeRename(profile),
      error: error => {
        if (error?.status === 404) {
          this.closeRename(profile);
          this.actionError = gone;
        } else {
          this.renameError = refusal(error, `Could not rename ${profile.name}.`);
        }
      },
    });
  }

  /** The row's theme choice: the profile's theme while enabled, otherwise "" for Default (R80). */
  themeChoice(profile: Profile): string {
    return this.colourThemes.enabled().some(theme => theme.id === profile.themeId) ? profile.themeId! : '';
  }

  /**
   * "" clears the theme; the list is read again either way (R49, R81). A refused change shows why and puts the
   * choice back: the re-read list may be unchanged, and then nothing would rewrite the select.
   */
  setTheme(profile: Profile, select: HTMLSelectElement): void {
    this.actionError = null;
    this.list.setTheme(profile.id, select.value || null, error => {
      select.value = this.themeChoice(profile);
      this.actionError = (error as { status?: number })?.status === 404
        ? gone
        : refusal(error, `Could not change the theme of ${profile.name}.`);
    });
  }

  /** The profile's download defaults; unset ones (or none from an older API) are null (R83). */
  defaultsOf(profile: Profile): ProfileDefaults {
    return { downloadKind: null, maxHeight: null, container: null, ...profile.defaults };
  }

  /**
   * Sends the three download defaults of a row ("" is unset); the list is read again either way (R49, R83).
   * A refused change shows why and puts the stored defaults back, as `setTheme` does.
   */
  setDefaults(profile: Profile, kind: HTMLSelectElement, height: HTMLSelectElement, container: HTMLSelectElement): void {
    this.actionError = null;
    const defaults: ProfileDefaults = {
      downloadKind: (kind.value || null) as DownloadKind | null,
      maxHeight: height.value ? Number(height.value) : null,
      container: (container.value || null) as PreferredContainer | null,
    };
    this.list.setDefaults(profile.id, defaults, error => {
      const stored = this.defaultsOf(profile);
      kind.value = stored.downloadKind ?? '';
      height.value = stored.maxHeight?.toString() ?? '';
      container.value = stored.container ?? '';
      this.actionError = (error as { status?: number })?.status === 404
        ? gone
        : refusal(error, `Could not change the download defaults of ${profile.name}.`);
    });
  }

  /** The profile's search defaults; unset ones (or none from an older API) are empty (R85). */
  searchDefaultsOf(profile: Profile): SearchDefaults {
    return { uploaded: null, length: null, features: [], order: null, sort: null, sortDirection: null, ...profile.searchDefaults };
  }

  /** The sort choice of a profile's search defaults, `key:direction` ("" is relevance). */
  sortChoice(defaults: SearchDefaults): string {
    return defaults.sort && defaults.sort !== 'relevance'
      ? `${defaults.sort}:${defaults.sortDirection ?? firstDirection(defaults.sort)}`
      : '';
  }

  /**
   * Sends all search defaults of a row, read from its `.search-defaults` part ("" is unset); the list is read again either way (R49, R85).
   * A refused change shows why and puts the stored search defaults back, as `setDefaults` does.
   */
  setSearchDefaults(profile: Profile, part: HTMLElement): void {
    this.actionError = null;
    const value = (name: string) => part.querySelector<HTMLSelectElement>(`select.${name}`)!.value;
    const boxes = Array.from(part.querySelectorAll<HTMLInputElement>('input.feature-choice'));
    const [sort, direction] = value('sort-choice').split(':');
    const defaults: SearchDefaults = {
      uploaded: value('uploaded-choice') || null,
      length: value('length-choice') || null,
      features: boxes.filter(box => box.checked).map(box => box.value),
      order: value('order-choice') || null,
      sort: (sort || null) as SortKey | null,
      sortDirection: (direction || null) as SortDirection | null,
    };
    this.list.setSearchDefaults(profile.id, defaults, error => {
      const stored = this.searchDefaultsOf(profile);
      const put = (name: string, text: string) => part.querySelector<HTMLSelectElement>(`select.${name}`)!.value = text;
      put('uploaded-choice', stored.uploaded ?? '');
      put('length-choice', stored.length ?? '');
      put('order-choice', stored.order ?? '');
      put('sort-choice', this.sortChoice(stored));
      boxes.forEach(box => box.checked = stored.features.includes(box.value));
      this.actionError = (error as { status?: number })?.status === 404
        ? gone
        : refusal(error, `Could not change the search defaults of ${profile.name}.`);
    });
  }

  /** Deletes after the user confirms (R48); the list is read again either way, so the current mark follows R47 (R49). */
  confirmDelete(profile: Profile): void {
    this.dialog.open(ConfirmDeleteProfileDialogComponent, { data: profile, width: '420px' })
      .afterClosed()
      .subscribe(confirmed => {
        if (confirmed) {
          this.delete(profile);
        }
      });
  }

  private delete(profile: Profile): void {
    this.actionError = null;
    this.deleting.add(profile.id);
    this.api.deleteProfile(profile.id).pipe(
      finalize(() => {
        this.deleting.delete(profile.id);
        this.list.reload();
      })
    ).subscribe({
      error: error => this.actionError = error?.status === 404
        ? gone
        : refusal(error, `Could not delete ${profile.name}.`),
    });
  }
}

const gone = 'This profile no longer exists.';
