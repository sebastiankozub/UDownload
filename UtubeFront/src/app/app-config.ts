import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** The API address used when the frontend config has none: the same origin as the frontend. */
export const FALLBACK_API_ADDRESS = '/api';

/**
 * The API address from what `config.json` held (R22): its `apiUrl` without a trailing `/`,
 * or the fallback when there is no usable address.
 */
export function apiAddressFrom(raw: unknown): string {
  const apiUrl = (raw as { apiUrl?: unknown } | null)?.apiUrl;
  const address = typeof apiUrl === 'string' ? apiUrl.trim().replace(/\/+$/, '') : '';
  return address || FALLBACK_API_ADDRESS;
}

/** The frontend config (`config.json` next to the app), read once at start. */
@Injectable({ providedIn: 'root' })
export class AppConfig {
  /** The API address (R22). */
  apiUrl = FALLBACK_API_ADDRESS;

  constructor(private http: HttpClient) { }

  /** Reads `config.json`; never fails, so the app starts even without it. */
  async load(): Promise<void> {
    let raw: unknown = null;
    try {
      raw = await firstValueFrom(this.http.get<unknown>('config.json'));
    } catch {
      // missing or unreadable: the fallback below applies
    }
    this.apiUrl = apiAddressFrom(raw);
  }
}
