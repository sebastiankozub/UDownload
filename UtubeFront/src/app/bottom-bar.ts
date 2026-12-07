import { Injectable, signal } from '@angular/core';
import { Portal } from '@angular/cdk/portal';

/** What the current page shows in the bottom bar. */
@Injectable({ providedIn: 'root' })
export class BottomBar {
  readonly content = signal<Portal<unknown> | null>(null);

  show(content: Portal<unknown>) {
    this.content.set(content);
  }

  clear(content: Portal<unknown>) {
    if (this.content() === content) {
      this.content.set(null);
    }
  }
}
