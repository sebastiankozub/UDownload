import { InjectionToken } from '@angular/core';

/**
 * Loads the app afresh at an address (a full page load), so nothing of the previous user stays in memory (R64).
 * The address already holds the base path (`Location.prepareExternalUrl`). A token so specs can see the loads.
 */
export const PAGE_LOAD = new InjectionToken<(url: string) => void>('PAGE_LOAD', {
  providedIn: 'root',
  factory: () => (url: string) => window.location.assign(url),
});
