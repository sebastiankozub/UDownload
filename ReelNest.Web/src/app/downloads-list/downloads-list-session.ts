import { Inject, Injectable, NgZone } from '@angular/core';
import { EVENT_SOURCE, SearchStream } from '../search-stream';
import { DownloadJob, ReelNestApiService } from '../service/reelnest-api.service';
import { DownloadJobs } from './download-jobs';
import { LibraryView } from './library-view';

/**
 * The library view of Downloaded files; it outlives the page, so leaving it keeps the sort and filters until a reload.
 * Also the download jobs the page follows while it is open (R97).
 */
@Injectable({ providedIn: 'root' })
export class DownloadsListSession {
  readonly view = new LibraryView();
  readonly jobs = new DownloadJobs();

  private readonly stream: SearchStream<DownloadJob>;
  /** True from opening the stream until `done` or leaving: a stream that stops running meanwhile failed. */
  private following = false;

  constructor(
    private api: ReelNestApiService,
    ngZone: NgZone,
    @Inject(EVENT_SOURCE) openStream: (url: string) => EventSource) {
    this.stream = new SearchStream<DownloadJob>(
      { running: 'Following downloads...', name: 'Downloads', items: 'job(s)' }, ngZone, openStream, '');
  }

  /**
   * Opens the downloads stream again (closing the last one) and shows only its jobs; `onFinished` when one this stream
   * saw queued or running finishes. A job dropped from the queue leaves the rows (R98).
   */
  followJobs(onFinished: () => void): void {
    this.jobs.clear();
    this.following = true;
    this.stream.start(
      this.api.getDownloadsStreamUrl(),
      job => {
        if (this.jobs.receive(job)) {
          onFinished();
        }
      },
      () => {
        this.following = false;
        return '';
      },
      { dropped: data => this.jobs.drop((JSON.parse(data) as { id: string }).id) });
  }

  stopJobs(): void {
    this.following = false;
    this.stream.stop(false);
  }

  /** For the bottom bar: e.g. `1 downloading · 2 waiting`, or why the stream failed. */
  jobsStatus(): string {
    return this.following && !this.stream.isRunning ? this.stream.statusMessage : this.jobs.summary();
  }
}
