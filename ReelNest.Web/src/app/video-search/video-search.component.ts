import { Component, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { BottomBar } from '../bottom-bar';
import { lengthChoices, orderChoices, uploadedChoices } from './filter-choices';
import { VideoSearchSession } from './video-search-session';

/** Shows the video search session; leaving the page keeps the search running (R14). */
@Component({
  selector: 'app-video-search',
  templateUrl: './video-search.component.html',
  styleUrl: './video-search.component.css',
  standalone: false
})
export class VideoSearchComponent implements OnInit, OnDestroy {
  /** Status line and Stop, shown in the bottom bar. */
  @ViewChild(CdkPortal, { static: true }) private bottomBarContent!: CdkPortal;

  readonly uploadedChoices = uploadedChoices;
  readonly lengthChoices = lengthChoices;
  readonly orderChoices = orderChoices;

  constructor(
    readonly session: VideoSearchSession,
    private bottomBar: BottomBar) {}

  ngOnInit(): void {
    this.bottomBar.show(this.bottomBarContent);
  }

  ngOnDestroy(): void {
    this.bottomBar.clear(this.bottomBarContent);
  }
}
