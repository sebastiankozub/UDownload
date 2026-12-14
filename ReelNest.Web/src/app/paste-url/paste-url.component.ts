import { Component, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { BottomBar } from '../bottom-bar';
import { PasteUrlSession } from './paste-url-session';

/** Lists the videos of a pasted YouTube link, or opens its video; leaving the page keeps the listing running (R14). */
@Component({
  selector: 'app-paste-url',
  templateUrl: './paste-url.component.html',
  styleUrl: './paste-url.component.css',
  standalone: false
})
export class PasteUrlComponent implements OnInit, OnDestroy {
  /** What the link is, status line and Stop, shown in the bottom bar. */
  @ViewChild(CdkPortal, { static: true }) private bottomBarContent!: CdkPortal;

  constructor(
    readonly session: PasteUrlSession,
    private bottomBar: BottomBar) {}

  ngOnInit(): void {
    this.bottomBar.show(this.bottomBarContent);
    this.session.pageShown = true;
  }

  ngOnDestroy(): void {
    this.bottomBar.clear(this.bottomBarContent);
    this.session.pageShown = false;
  }
}
