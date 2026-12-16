import { Component, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { CdkPortal } from '@angular/cdk/portal';
import { BottomBar } from '../bottom-bar';
import { DiskSpaceRefresh } from '../disk-space-refresh';
import { formatDuration, formatViews } from '../formatting';
import { ReelNestApiService } from '../service/reelnest-api.service';
import { ProfileList } from '../profiles/profile-list';
import { preselect } from './format-defaults';
import { FormatKind, FormatSelection } from './format-selection';

export interface AvManifest {
  id: string;
  title: string;
  url: string;
  channel?: string;
  uploader?: string;
  thumbnail?: string;
  viewCount?: number;
  duration?: number;
  uploadDate: Date;
  description: string;
  keywords: string[];
  audioStreams: AudioStream[];
  videoStreams: VideoStream[];
}

export interface VideoStream extends AvStream {
  videoCodec: string;
  videoQuality: string;
  videoResolution: string;
  /** Pixels; null when `yt-dlp` gives none. */
  height?: number | null;
}

export interface AudioStream extends AvStream {
  audioCodec: string;
  audioLanguage?: string;
  isAudioLanguageDefault?: boolean | string;
}

export interface AvStream {
  url: string;
  formatId: string;
  formatNote?: string;
  container: string;
  /** The file extension (`mp4`, `webm`, `m4a`); `container` may say `mp4_dash` (R84). */
  ext: string;
  size: string;
  bitrate: string;
  /** kbit/s as a number; null when unknown. */
  bitrateKbps?: number | null;
  hashId: string;
}

/** Shows the formats of one video and queues the selected ones for download. */
@Component({
  selector: 'file-quality-picker',
  standalone: false,
  templateUrl: './file-quality-picker.component.html',
  styleUrl: './file-quality-picker.component.css'
})
export class FileQualityPickerComponent implements OnInit, OnDestroy {
  /** Selection and Queue download, shown in the bottom bar. */
  @ViewChild(CdkPortal, { static: true }) private bottomBarContent!: CdkPortal;

  readonly audioColumns = ['formatId', 'formatNote', 'audioCodec', 'bitrate', 'size', 'audioLanguage'];
  readonly videoColumns = ['formatId', 'videoQuality', 'videoResolution', 'videoCodec', 'bitrate', 'size'];
  readonly formatDuration = formatDuration;
  readonly formatViews = formatViews;

  resourceId = '';
  avManifest?: AvManifest;
  audioStreams: AudioStream[] = [];
  videoStreams: VideoStream[] = [];
  selection = new FormatSelection();

  loading = false;
  fetchError: string | null = null;
  queueing = false;
  queued = false;
  queueError: string | null = null;

  constructor(
    private api: ReelNestApiService,
    private route: ActivatedRoute,
    private bottomBar: BottomBar,
    private profileList: ProfileList,
    private diskSpaceRefresh: DiskSpaceRefresh) {}

  ngOnInit(): void {
    this.bottomBar.show(this.bottomBarContent);
    this.route.paramMap.subscribe(params => {
      const videoId = params.get('videoId');
      if (videoId) {
        this.resourceId = videoId;
        this.fetchAvManifest();
      }
    });
  }

  ngOnDestroy(): void {
    this.bottomBar.clear(this.bottomBarContent);
  }

  fetchAvManifest() {
    const trimmedId = this.resourceId.trim();
    if (!trimmedId) {
      this.fetchError = 'Enter a video id or URL first.';
      return;
    }

    this.loading = true;
    this.fetchError = null;
    this.avManifest = undefined;
    this.audioStreams = [];
    this.videoStreams = [];
    this.resetQueueState();
    this.selection = new FormatSelection();

    this.api.fetchManifest(trimmedId).subscribe({
      next: (manifest: AvManifest) => {
        this.audioStreams = manifest.audioStreams;
        this.videoStreams = manifest.videoStreams;
        this.avManifest = manifest;
        this.preselect();
        this.loading = false;
      },
      error: error => {
        this.fetchError = error?.error?.detail ?? error?.error?.title ?? 'Failed to fetch the formats.';
        this.loading = false;
      }
    });
  }

  pick(kind: FormatKind, formatId: string) {
    this.resetQueueState();
    this.selection.pick(kind, formatId);
  }

  isSelected(kind: FormatKind, formatId: string): boolean {
    return this.selection.isSelected(kind, formatId);
  }

  /** The bottom bar line: what is going on, else what is selected. */
  statusMessage(): string {
    if (this.queueing) {
      return 'Queueing download...';
    }
    if (this.queueError) {
      return this.queueError;
    }
    if (this.queued) {
      return 'Download queued. It appears in Downloaded files when it is done.';
    }
    if (!this.avManifest) {
      return this.loading ? 'Loading formats...' : 'No video opened.';
    }

    const video = this.videoStreams.find(stream => stream.formatId === this.selection.videoFormatId);
    const audio = this.audioStreams.find(stream => stream.formatId === this.selection.audioFormatId);
    const parts = [
      video ? `video ${video.videoQuality ? `${video.videoQuality} (${video.formatId})` : video.formatId}` : null,
      audio ? `audio ${audio.formatId}` : null,
    ].filter(Boolean);

    return parts.length > 0 ? `Selected: ${parts.join(' + ')}` : 'Nothing selected: click an audio or a video format.';
  }

  downloadStreams() {
    const request = this.selection.request(this.avManifest?.id ?? '');
    if (!request || this.queueing) {
      return;
    }

    this.queueing = true;
    this.resetQueueState();

    this.api.postDownload(request).subscribe({
      next: () => {
        this.queueing = false;
        this.queued = true;
        // The top bar reads its counts again: Clear queue follows the waiting downloads (R98).
        this.diskSpaceRefresh.request();
      },
      error: error => {
        this.queueing = false;
        this.queueError = error?.error?.detail ?? error?.error?.title ?? 'Failed to queue the download.';
      }
    });
  }

  /** Selects what the current profile's defaults pick (R84); the user can still change it. */
  private preselect() {
    const chosen = preselect(this.videoStreams, this.audioStreams, this.profileList.current()?.defaults);
    if (chosen.videoFormatId) {
      this.selection.pick('video', chosen.videoFormatId);
    }
    if (chosen.audioFormatId) {
      this.selection.pick('audio', chosen.audioFormatId);
    }
  }

  private resetQueueState() {
    this.queued = false;
    this.queueError = null;
  }
}
