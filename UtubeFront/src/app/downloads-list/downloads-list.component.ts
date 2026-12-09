import { Component, OnDestroy, OnInit, ViewChild, computed, inject } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { MatDialog } from '@angular/material/dialog';
import { finalize } from 'rxjs';
import { BottomBar } from '../bottom-bar';
import { DiskSpaceRefresh } from '../disk-space-refresh';
import { formatFileSize } from '../formatting';
import { ScreenSize } from '../screen-size';
import { DownloadedFileItem, UtubeApiService } from '../service/utube.service';
import { ConfirmDeleteDialogComponent } from './confirm-delete-dialog.component';

/** Lists the library items in the download volume. */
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
  readonly formatFileSize = formatFileSize;

  files: DownloadedFileItem[] = [];
  loading = true;
  error: string | null = null;
  /** Why the last delete failed; the list stays visible. */
  deleteError: string | null = null;
  /** Paths with a delete request in flight. */
  readonly deleting = new Set<string>();

  constructor(
    private utubeService: UtubeApiService,
    private bottomBar: BottomBar,
    private diskSpace: DiskSpaceRefresh,
    private dialog: MatDialog) { }

  ngOnInit(): void {
    this.bottomBar.show(this.bottomBarContent);
    this.loadFiles();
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

    this.utubeService.getDownloadedFiles().subscribe({
      next: files => {
        this.files = files;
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
    this.deleting.add(file.path);

    this.utubeService.deleteDownloadedFile(file.path).pipe(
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

  private removeFile(file: DownloadedFileItem): void {
    this.files = this.files.filter(item => item.path !== file.path);
    this.diskSpace.request();
  }

  statusMessage(): string {
    if (this.loading) {
      return 'Loading files...';
    }
    if (this.error) {
      return 'Could not list the files.';
    }
    return this.files.length === 1 ? '1 file' : `${this.files.length} files`;
  }

  formatModifiedAt(value: string): string {
    if (!value) {
      return '-';
    }

    return new Date(value).toLocaleString();
  }
}
