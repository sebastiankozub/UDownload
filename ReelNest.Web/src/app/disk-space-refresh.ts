import { Injectable } from '@angular/core';
import { Subject } from 'rxjs';

/**
 * A page asks here for new top bar figures (the disk space; for an admin the waiting downloads, R98) when they may
 * have changed while it stays open.
 */
@Injectable({ providedIn: 'root' })
export class DiskSpaceRefresh {
  private readonly requests = new Subject<void>();
  readonly requested = this.requests.asObservable();

  request(): void {
    this.requests.next();
  }
}
