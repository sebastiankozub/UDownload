import { TestBed } from '@angular/core/testing';
import { NO_ERRORS_SCHEMA } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { PortalModule } from '@angular/cdk/portal';
import { DiskSpaceRefresh } from '../disk-space-refresh';
import { DownloadsListComponent } from './downloads-list.component';

describe('DownloadsListComponent refresh', () => {
  it('asks for new disk space figures too', async () => {
    await TestBed.configureTestingModule({
      imports: [PortalModule],
      declarations: [DownloadsListComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
      schemas: [NO_ERRORS_SCHEMA],
    }).compileComponents();
    let requests = 0;
    TestBed.inject(DiskSpaceRefresh).requested.subscribe(() => requests++);

    TestBed.createComponent(DownloadsListComponent).componentInstance.refresh();

    expect(requests).toBe(1);
  });
});
