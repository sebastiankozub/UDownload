import { Component, OnDestroy, OnInit, ViewChild, computed, inject } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { MatDialog } from '@angular/material/dialog';
import { finalize } from 'rxjs';
import { BottomBar } from '../bottom-bar';
import { DiskSpaceRefresh } from '../disk-space-refresh';
import { formatFileSize } from '../formatting';
import { ScreenSize } from '../screen-size';
import { DownloadedFileItem, ReelNestApiService } from '../service/reelnest-api.service';
import { ConfirmDeleteDialogComponent } from './confirm-delete-dialog.component';
import { ConfirmRemoveEmptyFoldersDialogComponent } from './confirm-remove-empty-folders-dialog.component';
import { DownloadsListSession } from './downloads-list-session';
import { sortMark } from '../video-list/search-sort';
import { fileType, LibrarySortKey, SizeBand, typeChoices } from './library-view';

/** Lists the library items in the download volume, in the sort and with the filters of the library view. */
@Component({
  selector: 'app-downloads-list',
  standalone: false,
  templateUrl: './downloads-list.component.html',
  styleUrl: './downloads-list.component.css'
})
export class DownloadsListComponent implements OnInit, OnDestroy {
  /** File count and Refresh, shown in the bottom bar. */
  @ViewChild(CdkPortal, { static: true }) private bottomBarContent!: CdkPortal;

  /** A phone has no room for the type and the date. */
  private readonly screen = inject(ScreenSize);
  readonly columns = computed(() => this.screen.size() === 'phone'
    ? ['name', 'size', 'play']
    : ['name', 'contentType', 'size', 'modified', 'play']);
  /** A phone's bottom bar has no room for the full name next to the status and Refresh. */
  readonly cleanLabel = computed(() => this.screen.size() === 'phone' ? 'Clean folders' : 'Remove empty folders');
  readonly formatFileSize = formatFileSize;
  readonly fileType = fileType;
  readonly sizeBands: { value: SizeBand, label: string }[] = [
    { value: '', label: 'Any size' },
    { value: 'under-100-mb', label: 'Under 100 MB' },
    { value: '100-mb-to-1-gb', label: '100 MB - 1 GB' },
    { value: 'over-1-gb', label: 'Over 1 GB' },
  ];

  /** Every file the server listed. */
  files: DownloadedFileItem[] = [];
  /** The files the table shows: filtered and sorted. */
  shown: DownloadedFileItem[] = [];
  /** The file types to filter by: those present, and the one picked even when no file has it any more. */
  types: string[] = [];
  loading = true;
  error: string | null = null;
  /** Why the last delete failed; the list stays visible. */
  deleteError: string | null = null;
  /** Paths with a delete request in flight. */
  readonly deleting = new Set<string>();
  /** Whether removing the empty folders is in flight. */
  cleaning = false;
  /** What the last removal of empty folders did, shown after the file count. */
  cleanResult: string | null = null;
  /** Why the last removal of empty folders failed; the list stays visible. */
  cleanError: string | null = null;
  /** Only an admin sees Delete and Remove empty folders: false until `Account/me` says admin, and when it fails (R91). */
  admin = false;

  constructor(
    private api: ReelNestApiService,
    private bottomBar: BottomBar,
    private diskSpace: DiskSpaceRefresh,
    private dialog: MatDialog,
    private session: DownloadsListSession) { }

  get view() {
    return this.session.view;
  }

  ngOnInit(): void {
    this.bottomBar.show(this.bottomBarContent);
    this.loadFiles();
    this.api.getMe().subscribe({
      next: me => this.admin = me.admin,
      error: () => this.admin = false,
    });
  }

  ngOnDestroy(): void {
    this.bottomBar.clear(this.bottomBarContent);
  }

  /** The Refresh button: the list and the disk space in the top bar. */
  refresh(): void {
    this.loadFiles();
    this.diskSpace.request();
  }

  loadFiles(): void {
    this.loading = true;
    this.error = null;
    this.deleteError = null;
    this.cleanResult = null;
    this.cleanError = null;

    this.api.getDownloadedFiles().subscribe({
      next: files => {
        this.files = files;
        this.update();
        this.loading = false;
      },
      error: error => {
        console.error('Failed to load downloaded files:', error);
        this.error = error?.error?.detail ?? error?.error?.title ?? 'Failed to load downloaded files.';
        this.loading = false;
      }
    });
  }

  confirmDelete(file: DownloadedFileItem): void {
    this.dialog.open(ConfirmDeleteDialogComponent, { data: file, width: '420px' })
      .afterClosed()
      .subscribe(confirmed => {
        if (confirmed) {
          this.deleteFile(file);
        }
      });
  }

  private deleteFile(file: DownloadedFileItem): void {
    this.deleteError = null;
    this.cleanResult = null;
    this.deleting.add(file.path);

    this.api.deleteDownloadedFile(file.path).pipe(
      finalize(() => this.deleting.delete(file.path))
    ).subscribe({
      next: () => this.removeFile(file),
      error: error => {
        console.error('Failed to delete a file:', error);
        if (error.status === 404) {
          this.removeFile(file);
          this.deleteError = `${file.name} was already gone.`;
        } else {
          this.deleteError = `Could not delete ${file.name}.`;
        }
      }
    });
  }

  /** Removes the empty folders after the user confirms (R39). */
  confirmRemoveEmptyFolders(): void {
    this.dialog.open(ConfirmRemoveEmptyFoldersDialogComponent, { width: '420px' })
      .afterClosed()
      .subscribe(confirmed => {
        if (confirmed) {
          this.removeEmptyFolders();
        }
      });
  }

  private removeEmptyFolders(): void {
    this.cleanResult = null;
    this.cleanError = null;
    this.cleaning = true;

    this.api.removeEmptyFolders().pipe(
      finalize(() => this.cleaning = false)
    ).subscribe({
      next: ({ removed }) => this.cleanResult = removed === 0 ? 'No empty folders'
        : removed === 1 ? 'Removed 1 empty folder' : `Removed ${removed} empty folders`,
      error: error => {
        console.error('Failed to remove the empty folders:', error);
        this.cleanError = 'Could not remove the empty folders.';
      }
    });
  }

  private removeFile(file: DownloadedFileItem): void {
    this.files = this.files.filter(item => item.path !== file.path);
    this.update();
    this.diskSpace.request();
  }

  /** Draws the list again after the files, the sort or a filter changed. */
  update(): void {
    this.shown = this.view.apply(this.files);
    const types = typeChoices(this.files);
    this.types = this.view.type && !types.includes(this.view.type) ? [...types, this.view.type] : types;
  }

  sortBy(key: LibrarySortKey): void {
    this.view.sortBy(key);
    this.update();
  }

  /** The sort when its column is not shown (a phone shows no Type or Modified), e.g. `type ▲`; else empty. */
  hiddenSort(): string {
    const key = this.view.sortKey;
    const column = key === 'type' ? 'contentType' : key;
    return key && !this.columns().includes(column!) ? `${key} ${this.sortMark(key)}` : '';
  }

  resetSort(): void {
    this.view.resetSort();
    this.update();
  }

  sortMark(key: LibrarySortKey): string {
    return sortMark(this.view.sortKey === key, this.view.sortDirection);
  }

  clearFilters(): void {
    this.view.clearFilters();
    this.update();
  }

  statusMessage(): string {
    if (this.loading) {
      return 'Loading files...';
    }
    if (this.error) {
      return 'Could not list the files.';
    }
    const count = this.files.length === 1 ? '1 file' : `${this.files.length} files`;
    const listed = this.view.hasFilters ? `${this.shown.length} of ${count}` : count;
    return this.cleanResult ? `${listed} · ${this.cleanResult}` : listed;
  }

  formatModifiedAt(value: string): string {
    if (!value) {
      return '-';
    }

    return new Date(value).toLocaleString();
  }
}
