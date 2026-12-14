import { Injectable, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { BreakpointObserver } from '@angular/cdk/layout';
import { map } from 'rxjs';

/** Screen size in the words of `domain.md`; CSS `@media` rules use the same widths. */
export type Size = 'phone' | 'tablet' | 'desktop';

export const phoneQuery = '(max-width: 599.98px)';
export const tabletQuery = '(max-width: 1023.98px)';

@Injectable({ providedIn: 'root' })
export class ScreenSize {
  readonly size = toSignal(
    inject(BreakpointObserver).observe([phoneQuery, tabletQuery]).pipe(
      map(({ breakpoints }): Size =>
        breakpoints[phoneQuery] ? 'phone' : breakpoints[tabletQuery] ? 'tablet' : 'desktop')),
    { initialValue: 'desktop' as Size });
}
