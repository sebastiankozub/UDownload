import { Injectable } from '@angular/core';
import { LibraryView } from './library-view';

/** The library view of Downloaded files; it outlives the page, so leaving it keeps the sort and filters until a reload. */
@Injectable({ providedIn: 'root' })
export class DownloadsListSession {
  readonly view = new LibraryView();
}
