import { TestBed } from '@angular/core/testing';
import { BreakpointObserver } from '@angular/cdk/layout';
import { of } from 'rxjs';
import { ScreenSize, phoneQuery, tabletQuery } from './screen-size';

/** A breakpoint observer that answers as a window of the given width would. */
function windowOf(width: number) {
  const matches = (query: string) =>
    query === phoneQuery ? width < 600 : query === tabletQuery ? width < 1024 : false;
  return {
    observe: (queries: string[]) => of({
      matches: queries.some(matches),
      breakpoints: Object.fromEntries(queries.map(query => [query, matches(query)])),
    }),
  };
}

describe('ScreenSize', () => {
  for (const [width, size] of [[375, 'phone'], [599, 'phone'], [600, 'tablet'], [768, 'tablet'], [1023, 'tablet'], [1024, 'desktop'], [1280, 'desktop']] as const) {
    it(`calls a ${width} px window ${size}`, () => {
      TestBed.configureTestingModule({ providers: [{ provide: BreakpointObserver, useValue: windowOf(width) }] });

      expect(TestBed.inject(ScreenSize).size()).toBe(size);
    });
  }
});
