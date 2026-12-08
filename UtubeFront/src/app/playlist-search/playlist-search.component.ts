import { Component, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { CdkVirtualScrollViewport } from '@angular/cdk/scrolling';
import { Subscription } from 'rxjs';
import { BottomBar } from '../bottom-bar';
import { PlaylistResult } from '../service/utube.service';
import { PlaylistSearchSession } from './playlist-search-session';

/** Shows the playlist search session: playlists on the left, the opened playlist's videos on the right (R14). */
@Component({
  selector: 'app-playlist-search',
  templateUrl: './playlist-search.component.html',
  styleUrls: ['../search-panel-page.css', './playlist-search.component.css'],
  standalone: false
})
export class PlaylistSearchComponent implements OnInit, OnDestroy {
  /** Pixels; the row height in the CSS must match. */
  readonly rowHeight = 64;

  /** Search status and Stop, shown in the bottom bar. */
  @ViewChild(CdkPortal, { static: true }) private bottomBarContent!: CdkPortal;

  private scrolling?: Subscription;

  /** As in `VideoListComponent`: a viewport made together with its page must measure itself again. */
  @ViewChild(CdkVirtualScrollViewport) private set viewport(viewport: CdkVirtualScrollViewport | undefined) {
    this.scrolling?.unsubscribe();
    if (!viewport) {
      return;
    }

    const offset = this.session.playlistsScrollOffset;
    requestAnimationFrame(() => {
      viewport.checkViewportSize();
      viewport.scrollToOffset(offset);
    });
    this.scrolling = viewport.elementScrolled().subscribe(() => {
      this.session.playlistsScrollOffset = viewport.measureScrollOffset('top');
    });
  }

  constructor(
    readonly session: PlaylistSearchSession,
    private bottomBar: BottomBar) {}

  ngOnInit(): void {
    this.bottomBar.show(this.bottomBarContent);
  }

  ngOnDestroy(): void {
    this.bottomBar.clear(this.bottomBarContent);
    this.scrolling?.unsubscribe();
  }

  trackById(_: number, playlist: PlaylistResult): string {
    return playlist.id;
  }
}
