import { Component, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { CdkVirtualScrollViewport } from '@angular/cdk/scrolling';
import { Subscription } from 'rxjs';
import { BottomBar } from '../bottom-bar';
import { ScreenSize } from '../screen-size';
import { formatViews } from '../formatting';
import { ChannelResult } from '../service/reelnest-api.service';
import { ChannelSearchSession } from './channel-search-session';

/** Shows the channel search session: channels on the left, the opened channel's videos on the right (R14). */
@Component({
  selector: 'app-channel-search',
  templateUrl: './channel-search.component.html',
  styleUrls: ['../search-panel-page.css', './channel-search.component.css'],
  standalone: false
})
export class ChannelSearchComponent implements OnInit, OnDestroy {
  /** Pixels; the row height in the CSS must match. */
  readonly rowHeight = 64;

  /** Search status and Stop, shown in the bottom bar. */
  @ViewChild(CdkPortal, { static: true }) private bottomBarContent!: CdkPortal;

  private scrolling?: Subscription;
  private readonly screen = inject(ScreenSize);
  /** On a phone the list and the panel take turns; Back shows the list again. */
  private backToList = false;

  get listShown(): boolean {
    return this.screen.size() !== 'phone' || !this.session.opened || this.backToList;
  }

  get panelShown(): boolean {
    return !!this.session.opened && (this.screen.size() !== 'phone' || !this.backToList);
  }

  get backShown(): boolean {
    return this.screen.size() === 'phone';
  }

  open(channel: ChannelResult) {
    this.backToList = false;
    this.session.open(channel);
  }

  back() {
    this.backToList = true;
  }

  /** As in `VideoListComponent`: a viewport made together with its page must measure itself again. */
  @ViewChild(CdkVirtualScrollViewport) private set viewport(viewport: CdkVirtualScrollViewport | undefined) {
    this.scrolling?.unsubscribe();
    if (!viewport) {
      return;
    }

    const offset = this.session.channelsScrollOffset;
    requestAnimationFrame(() => {
      viewport.checkViewportSize();
      viewport.scrollToOffset(offset);
    });
    this.scrolling = viewport.elementScrolled().subscribe(() => {
      this.session.channelsScrollOffset = viewport.measureScrollOffset('top');
    });
  }

  constructor(
    readonly session: ChannelSearchSession,
    private bottomBar: BottomBar) {}

  ngOnInit(): void {
    this.bottomBar.show(this.bottomBarContent);
  }

  ngOnDestroy(): void {
    this.bottomBar.clear(this.bottomBarContent);
    this.scrolling?.unsubscribe();
  }

  trackById(_: number, channel: ChannelResult): string {
    return channel.id;
  }

  /** Handle and followers, as far as YouTube tells them; "-" when it tells neither. */
  subline(channel: ChannelResult): string {
    const followers = channel.followers ? `${formatViews(channel.followers)} subscribers` : '';
    return [channel.handle, followers].filter(part => part).join(' · ') || '-';
  }
}
