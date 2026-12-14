import { TestBed } from '@angular/core/testing';
import { NO_ERRORS_SCHEMA } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { PortalModule } from '@angular/cdk/portal';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { DiskSpaceRefresh } from '../disk-space-refresh';
import { DownloadedFileItem } from '../service/reelnest-api.service';
import { DownloadsListComponent } from './downloads-list.component';

describe('DownloadsListComponent and the disk space', () => {
  let requests: number;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PortalModule],
      declarations: [DownloadsListComponent],
      providers: [
        provideHttpClient(), provideHttpClientTesting(),
        { provide: MatDialog, useValue: { open: () => ({ afterClosed: () => of(true) }) } },
      ],
      schemas: [NO_ERRORS_SCHEMA],
    }).compileComponents();
    requests = 0;
    TestBed.inject(DiskSpaceRefresh).requested.subscribe(() => requests++);
  });

  const page = () => TestBed.createComponent(DownloadsListComponent).componentInstance;

  it('asks for new figures on Refresh', () => {
    page().refresh();

    expect(requests).toBe(1);
  });

  it('asks for new figures after a delete', () => {
    page().confirmDelete({ path: 'a.mp4', name: 'a.mp4' } as DownloadedFileItem);

    TestBed.inject(HttpTestingController).expectOne(request => request.method === 'DELETE').flush(null);

    expect(requests).toBe(1);
  });
});
