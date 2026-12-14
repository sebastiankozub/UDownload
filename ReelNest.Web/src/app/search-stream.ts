import { InjectionToken, NgZone } from '@angular/core';
import { SearchFailure } from './service/reelnest-api.service';

/** Opens a search stream; specs replace it with a fake. */
export const EVENT_SOURCE = new InjectionToken<(url: string) => EventSource>('EVENT_SOURCE', {
  providedIn: 'root',
  factory: () => (url: string) => new EventSource(url),
});

/** The words a stream's status line uses, e.g. "Searching...", "Search failed: ...", "3 result(s)". */
export interface StreamWords {
  running: string;
  name: string;
  items: string;
}

/**
 * One server-sent stream of results (a search, or a playlist's videos) and its status line:
 * received count, done, failed (R12), closed, or stopped by the user (R13).
 */
export class SearchStream<T> {
  /** Items received by the current run. */
  received = 0;
  statusMessage: string;
  isRunning = false;

  private eventSource?: EventSource;

  constructor(
    private words: StreamWords,
    private ngZone: NgZone,
    private openStream: (url: string) => EventSource,
    readyMessage: string) {
    this.statusMessage = readyMessage;
  }

  /**
   * Stops any current run and opens `url`. `doneMessage` gets the data of the `done` event
   * and may give its own status; otherwise "Done. Received N ...". `onEvent` takes other named events
   * by name, e.g. the `link` event of a pasted link, with their data.
   */
  start(
    url: string,
    onItem: (item: T) => void,
    doneMessage?: (data: string, received: number) => string | undefined,
    onEvent: Record<string, (data: string) => void> = {}) {
    this.stop(false);
    this.received = 0;
    this.isRunning = true;
    this.statusMessage = this.words.running;

    const eventSource = this.openStream(url);
    this.eventSource = eventSource;

    eventSource.onmessage = (event) => {
      this.ngZone.run(() => {
        onItem(JSON.parse(event.data) as T);
        this.received++;
        this.statusMessage = `Received ${this.received} ${this.words.items}...`;
      });
    };

    for (const [name, handle] of Object.entries(onEvent)) {
      eventSource.addEventListener(name, (event) => {
        this.ngZone.run(() => handle((event as MessageEvent).data));
      });
    }

    eventSource.addEventListener('done', (event) => {
      this.ngZone.run(() => {
        // Closed first: a stream left open would reconnect and run the listing again.
        this.isRunning = false;
        this.closeStream();
        this.statusMessage = this.readDone(doneMessage, (event as MessageEvent).data)
          ?? `Done. Received ${this.received} ${this.words.items}.`;
      });
    });

    eventSource.addEventListener('failed', (event) => {
      this.ngZone.run(() => {
        const failure = JSON.parse((event as MessageEvent).data) as SearchFailure;
        this.isRunning = false;
        this.statusMessage = failure.kind === 'rejected'
          ? `${this.words.name} rejected: ${failure.message}`
          : this.received > 0
            ? `Failed after ${this.received} ${this.words.items}: ${failure.message}`
            : `${this.words.name} failed: ${failure.message}`;
        this.closeStream();
      });
    });

    eventSource.onerror = () => {
      this.ngZone.run(() => {
        if (!this.isRunning) {
          return;
        }

        this.isRunning = false;
        this.statusMessage = this.received > 0
          ? `Stream closed after ${this.received} ${this.words.items}.`
          : `${this.words.name} stream failed.`;
        this.closeStream();
      });
    };
  }

  stop(updateStatus = true) {
    if (updateStatus && this.isRunning) {
      this.statusMessage = `Stopped after ${this.received} ${this.words.items}.`;
    }

    this.isRunning = false;
    this.closeStream();
  }

  private readDone(doneMessage: ((data: string, received: number) => string | undefined) | undefined, data: string) {
    try {
      return doneMessage?.(data, this.received);
    } catch {
      return undefined;
    }
  }

  private closeStream() {
    this.eventSource?.close();
    this.eventSource = undefined;
  }
}

/** An emptied number input gives null; the server takes 1-10000 whole results. */
export function clampCount(count: number | null): number {
  return count ? Math.min(10000, Math.max(1, Math.round(count))) : 20;
}
