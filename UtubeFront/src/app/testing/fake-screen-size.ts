import { signal } from '@angular/core';
import { ScreenSize, Size } from '../screen-size';

/** Provides a `ScreenSize` fixed at the given size; `set` changes it during the spec. */
export function fakeScreenSize(size: Size) {
  const current = signal(size);
  return {
    provider: { provide: ScreenSize, useValue: { size: current.asReadonly() } },
    set: (next: Size) => current.set(next),
  };
}
