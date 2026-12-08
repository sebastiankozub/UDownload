import { Component, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { BottomBar } from '../bottom-bar';
import { DiskSpaceRefresh } from '../disk-space-refresh';
import { formatFileSize } from '../formatting';
import { DownloadedFileItem, UtubeApiService } from '../service/utube.service';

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

  readonly columns = ['name', 'contentType', 'size', 'modified', 'play'];
  readonly formatFileSize = formatFileSize;

  files: DownloadedFileItem[] = [];
  loading = true;
  error: string | null = null;

  constructor(
    private utubeService: UtubeApiService,
    private bottomBar: BottomBar,
    private diskSpace: DiskSpaceRefresh) { }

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
