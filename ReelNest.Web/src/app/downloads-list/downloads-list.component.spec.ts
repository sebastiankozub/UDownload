import { Component } from '@angular/core';
import { PortalModule } from '@angular/cdk/portal';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideNoopAnimations } from '@angular/platform-browser/animations';

import { AppModule } from '../app.module';
import { BottomBar } from '../bottom-bar';
import { DiskSpaceRefresh } from '../disk-space-refresh';
import { formatFileSize } from '../formatting';
import { EVENT_SOURCE } from '../search-stream';
import { DownloadedFileItem, DownloadJob, Me, Profile } from '../service/reelnest-api.service';
import { ProfileList } from '../profiles/profile-list';
import { DownloadsListComponent } from './downloads-list.component';
import { fakeScreenSize } from '../testing/fake-screen-size';
import { FakeStream } from '../testing/fake-stream';

/** The bottom bar, as `AppComponent` shows it. */
@Component({
  template: `<footer><ng-template [cdkPortalOutlet]="bottomBar.content()" /></footer>`,
  standalone: false
})
class BottomBarHostComponent {
  constructor(readonly bottomBar: BottomBar) {}
}

const file = (name: string, isPlayable: boolean): DownloadedFileItem => ({
  name, path: `V [id]/${name}`, sizeBytes: 2048, modifiedAtUtc: '2026-12-01T10:00:00Z', contentType: 'video/mp4', isPlayable, folderKind: '',
});
const me = (admin: boolean): Me => ({ id: 'o', name: 'Owner', admin, mode: 'local' });

describe('DownloadsListComponent', () => {
  let fixture: ComponentFixture<DownloadsListComponent>;
  let bar: ComponentFixture<BottomBarHostComponent>;
  let http: HttpTestingController;
  let screen: ReturnType<typeof fakeScreenSize>;
  /** Every downloads stream the page opened, the last one last. */
  let streams: FakeStream[];

  const expectMe = () => http.expectOne(request => request.url.endsWith('/Account/me'));

  beforeEach(async () => {
    screen = fakeScreenSize('desktop');
    streams = [];
    await TestBed.configureTestingModule({
      imports: [AppModule, PortalModule],
      declarations: [BottomBarHostComponent],
      providers: [
        provideNoopAnimations(), provideHttpClientTesting(), screen.provider,
        { provide: EVENT_SOURCE, useValue: (url: string) => {
          const stream = new FakeStream(url);
          streams.push(stream);
          return stream as unknown as EventSource;
        } },
      ],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
    http.expectOne('config.json').flush({});
    bar = TestBed.createComponent(BottomBarHostComponent);
    fixture = TestBed.createComponent(DownloadsListComponent);
    fixture.detectChanges();
    http.expectOne(request => request.url.endsWith('/StreamStorage/files'))
      .flush([file('a #1.mp4', true), file('b.part', false)]);
    expectMe().flush(me(true));
    fixture.detectChanges();
    bar.detectChanges();
  });

  const rows = () => Array.from<HTMLElement>(fixture.nativeElement.querySelectorAll('tr[mat-row]'));
  const actions = (row: HTMLElement) =>
    Array.from(row.querySelectorAll('a, button')).map(element => element.textContent!.trim());

  const headers = () => Array.from<HTMLElement>(fixture.nativeElement.querySelectorAll('th[mat-header-cell]'))
    .map(cell => cell.className.match(/mat-column-(\w+)/)![1]);

  for (const size of ['tablet', 'desktop'] as const) {
    it(`shows every column on a ${size}`, () => {
      screen.set(size);
      fixture.detectChanges();

      expect(headers()).toEqual(['name', 'contentType', 'size', 'modified', 'play']);
    });
  }

  it('shows only name, size and the actions on a phone', () => {
    screen.set('phone');
    fixture.detectChanges();

    expect(headers()).toEqual(['name', 'size', 'play']);
  });

  it('offers Delete on every row, next to Play when there is one', () => {
    expect(rows().map(actions)).toEqual([['Play', 'Delete'], ['Delete']]);
  });

  describe('who may delete (R91)', () => {
    const barButtons = () => Array.from<HTMLElement>((bar.nativeElement as HTMLElement).querySelectorAll('button'))
      .map(element => element.textContent!.trim());

    /** Opens the page again; `Account/me` answers `answer`, fails on 'fail', or stays unanswered on null. */
    const reopen = (answer: Me | 'fail' | null) => {
      fixture.destroy();
      fixture = TestBed.createComponent(DownloadsListComponent);
      fixture.detectChanges();
      http.expectOne(request => request.url.endsWith('/StreamStorage/files'))
        .flush([file('a #1.mp4', true), file('b.part', false)]);
      if (answer === 'fail') {
        expectMe().flush(null, { status: 500, statusText: 'Error' });
      } else if (answer) {
        expectMe().flush(answer);
      }
      fixture.detectChanges();
      bar.detectChanges();
    };

    it('shows Delete and Remove empty folders to an admin', () => {
      reopen(me(true));

      expect(rows().map(actions)).toEqual([['Play', 'Delete'], ['Delete']]);
      expect(barButtons()).toEqual(['Remove empty folders', 'Refresh']);
    });

    it('hides Delete and Remove empty folders from a user', () => {
      reopen(me(false));

      expect(rows().map(actions)).toEqual([['Play'], []]);
      expect(barButtons()).toEqual(['Refresh']);
    });

    it('hides both until me says admin', () => {
      reopen(null);

      expect(rows().map(actions)).toEqual([['Play'], []]);
      expect(barButtons()).toEqual(['Refresh']);
      expect(fixture.componentInstance.statusMessage()).toBe('2 files');

      expectMe().flush(null, { status: 500, statusText: 'Error' });
      fixture.detectChanges();
      bar.detectChanges();

      expect(rows().map(actions)).toEqual([['Play'], []]);
      expect(barButtons()).toEqual(['Refresh']);
    });
  });

  const settle = async () => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };
  const dialog = () => document.querySelector<HTMLElement>('mat-dialog-container');
  const askToDelete = async (row: number) => {
    rows()[row].querySelector<HTMLButtonElement>('button.delete')!.click();
    await settle();
  };
  const press = async (label: string) => {
    Array.from(dialog()!.querySelectorAll('button')).find(button => button.textContent!.trim() === label)!.click();
    await settle();
  };

  afterEach(() => TestBed.inject(MatDialog).closeAll());

  it('asks first, naming the file and its size, and sends nothing when cancelled', async () => {
    await askToDelete(0);
    expect(dialog()?.textContent).toContain('a #1.mp4');
    expect(dialog()?.textContent).toContain(formatFileSize(2048));

    await press('Cancel');

    expect(dialog()).toBeNull();
    http.verify();
    expect(rows().length).toBe(2);
  });

  it('sends nothing when the dialog is dismissed by a click outside', async () => {
    await askToDelete(0);

    document.querySelector<HTMLElement>('.cdk-overlay-backdrop')!.click();
    await settle();

    expect(dialog()).toBeNull();
    http.verify();
  });

  const expectDelete = () => http.expectOne(request =>
    request.method === 'DELETE' && request.url.endsWith(`/StreamStorage/files?path=${encodeURIComponent('V [id]/a #1.mp4')}`));
  const names = () => rows().map(row => row.querySelector('td')!.textContent!.trim());

  it('deletes on confirm and updates the rows and the file count', async () => {
    await askToDelete(0);
    await press('Delete');

    expectDelete().flush(null, { status: 204, statusText: 'No Content' });
    await settle();

    expect(names()).toEqual(['b.part']);
    expect(fixture.componentInstance.statusMessage()).toBe('1 file');
  });

  const failDelete = async (status: number) => {
    await askToDelete(0);
    await press('Delete');
    expectDelete().flush(null, { status, statusText: 'Error' });
    await settle();
  };

  it('shows why a delete failed and keeps the list', async () => {
    await failDelete(500);

    expect(fixture.nativeElement.querySelector('.error')?.textContent).toContain('Could not delete a #1.mp4.');
    expect(names()).toEqual(['a #1.mp4', 'b.part']);
  });

  it('drops a file that is already gone from the list', async () => {
    await failDelete(404);

    expect(fixture.nativeElement.querySelector('.error')?.textContent).toContain('a #1.mp4 was already gone.');
    expect(names()).toEqual(['b.part']);
  });

  it('disables Delete on a row while that file is being deleted', async () => {
    const buttons = () => rows().map(row => row.querySelector<HTMLButtonElement>('button.delete')!.disabled);
    await askToDelete(0);
    await press('Delete');

    expect(buttons()).toEqual([true, false]);

    expectDelete().flush(null, { status: 500, statusText: 'Error' });
    await settle();
    expect(buttons()).toEqual([false, false]);
  });

  describe('group by video (R92, R93)', () => {
    const profile = (byVideo: boolean): Profile => ({ id: 'p1', name: 'Home', current: true, libraryGrouping: { byVideo } });
    const stored = (path: string, sizeBytes: number, day: number): DownloadedFileItem => ({
      name: path.split('/').pop()!, path, sizeBytes, modifiedAtUtc: new Date(2026, 11, day, 12).toISOString(),
      contentType: 'video/mp4', isPlayable: true, folderKind: '',
    });
    const library = [
      stored('abc/merge/720p-22/a.mp4', 100, 4),
      stored('def/audio/medium-140/d.m4a', 30, 3),
      stored('loose.mp4', 7, 2),
      stored('abc/video/720p-247/b.webm', 40, 1),
    ];
    const folderSizes = [{ name: 'abc', sizeBytes: 115 }, { name: 'def', sizeBytes: 30 }];
    const expectFolders = () => http.expectOne(request => request.url.endsWith('/StreamStorage/folders'));
    const box = () => fixture.nativeElement.querySelector('mat-checkbox input') as HTMLInputElement;
    const shownRows = () => rows().map(row => row.classList.contains('group-row')
      ? `[${row.textContent!.replace(/\s+/g, ' ').trim()}]`
      : row.querySelector('td')!.textContent!.trim());

    /** Opens the page with the current profile grouped or not; folder sizes are not answered yet. */
    const open = (byVideo: boolean, admin = false) => {
      TestBed.inject(ProfileList).profiles.set([profile(byVideo)]);
      fixture.destroy();
      fixture = TestBed.createComponent(DownloadsListComponent);
      fixture.detectChanges();
      http.expectOne(request => request.url.endsWith('/StreamStorage/files')).flush(library);
      expectMe().flush(me(admin));
      fixture.detectChanges();
    };

    it('reads the folder sizes again after a delete, so the header follows the disk', async () => {
      open(true, true);
      expectFolders().flush(folderSizes);
      await settle();

      rows().find(row => row.querySelector('td')?.textContent?.trim() === 'a.mp4')!
        .querySelector<HTMLButtonElement>('button.delete')!.click();
      await settle();
      Array.from(dialog()!.querySelectorAll('button')).find(element => element.textContent!.trim() === 'Delete')!.click();
      await settle();
      http.expectOne(request => request.method === 'DELETE').flush(null, { status: 204, statusText: 'No Content' });
      await settle();
      expectFolders().flush([{ name: 'abc', sizeBytes: 15 }, { name: 'def', sizeBytes: 30 }]);
      await settle();

      expect(shownRows()).toEqual([
        `[def · 1 file · ${formatFileSize(30)}]`, 'd.m4a',
        `[abc · 1 file · ${formatFileSize(15)}]`, 'b.webm',
        `[Other files · 1 file · ${formatFileSize(7)}]`, 'loose.mp4',
      ]);
    });

    it('groups by video when the current profile says so', async () => {
      open(true);
      expectFolders().flush(folderSizes);
      await settle();

      expect(box().checked).toBeTrue();
      expect(shownRows()).toEqual([
        `[abc · 2 files · ${formatFileSize(115)}]`, 'a.mp4', 'b.webm',
        `[def · 1 file · ${formatFileSize(30)}]`, 'd.m4a',
        `[Other files · 1 file · ${formatFileSize(7)}]`, 'loose.mp4',
      ]);

      open(false);
      await settle();

      expect(box().checked).toBeFalse();
      http.expectNone(request => request.url.endsWith('/StreamStorage/folders'));
      expect(shownRows()).toEqual(['a.mp4', 'd.m4a', 'loose.mp4', 'b.webm']);
    });

    it('saves the grouping on the current profile', async () => {
      open(false);
      await settle();
      const expectPut = () => http.expectOne(request => request.method === 'PUT' && request.url.endsWith('/Profiles/p1/library-grouping'));
      const expectProfiles = () => http.expectOne(request => request.method === 'GET' && request.url.endsWith('/Profiles'));

      box().click();
      await settle();
      const tick = expectPut();
      expect(tick.request.body).toEqual({ byVideo: true });
      tick.flush(profile(true));
      expectProfiles().flush([profile(true)]);
      await settle();
      expectFolders().flush(folderSizes);
      await settle();

      expect(box().checked).toBeTrue();
      expect(shownRows()[0]).toBe(`[abc · 2 files · ${formatFileSize(115)}]`);

      box().click();
      await settle();
      const untick = expectPut();
      expect(untick.request.body).toEqual({ byVideo: false });
      untick.flush(null, { status: 500, statusText: 'Error' });
      expectProfiles().flush([profile(true)]);
      await settle();

      expect(box().checked).toBeTrue();
      expect(fixture.nativeElement.querySelector('.error')?.textContent).toContain('Could not save the grouping.');
      expect(shownRows()[0]).toBe(`[abc · 2 files · ${formatFileSize(115)}]`);
    });
  });

  describe('download jobs (R97)', () => {
    const job = (id: string, state: DownloadJob['state'], changes: Partial<DownloadJob> = {}): DownloadJob => ({
      id, videoId: id, videoFormatId: '160', audioFormatId: '140', state,
      file: 0, percent: null, size: null, speed: null, eta: null, error: null, ...changes,
    });
    const running = (id: string, percent: number) =>
      job(id, 'running', { file: 1, percent, size: '190.70KiB', speed: '1.86MiB/s', eta: '00:00' });
    const three = [file('a.mp4', true), file('b.mp4', true), file('c.mp4', true)];
    const expectFiles = () => http.expectOne(request => request.url.endsWith('/StreamStorage/files'));
    const expectFolders = () => http.expectOne(request => request.url.endsWith('/StreamStorage/folders'));
    const jobLines = () => Array.from<HTMLElement>(fixture.nativeElement.querySelectorAll('.jobs .job'))
      .map(row => row.textContent!.replace(/\s+/g, ' ').trim());
    const status = () => fixture.componentInstance.statusMessage();
    const stream = () => streams[streams.length - 1];
    let diskSpace: jasmine.Spy;

    /** Opens the page again on three files, grouped by video or not; the folder sizes are answered. */
    const open = async (byVideo = false) => {
      TestBed.inject(ProfileList).profiles.set([{ id: 'p1', name: 'Home', current: true, libraryGrouping: { byVideo } }]);
      fixture.destroy();
      fixture = TestBed.createComponent(DownloadsListComponent);
      fixture.detectChanges();
      expectFiles().flush(three);
      expectMe().flush(me(false));
      if (byVideo) {
        expectFolders().flush([]);
      }
      await settle();
      diskSpace = spyOn(TestBed.inject(DiskSpaceRefresh), 'request');
    };
    const send = async (...jobs: DownloadJob[]) => {
      for (const sent of jobs) {
        stream().send(sent);
      }
      await settle();
    };

    it('shows each job from the stream and updates it in place', async () => {
      await open();

      expect(stream().url).toBe('/api/Downloads/stream');
      expect(fixture.nativeElement.querySelector('.jobs')).toBeNull();

      await send(job('A', 'finished'), running('C', 16.3));

      expect(jobLines()).toEqual([
        'C 160+140 file 1 of 2 · 16.3% of 190.70KiB at 1.86MiB/s · 00:00 left',
        'A 160+140 finished',
      ]);

      await send(running('C', 33.0));

      expect(jobLines()).toEqual([
        'C 160+140 file 1 of 2 · 33% of 190.70KiB at 1.86MiB/s · 00:00 left',
        'A 160+140 finished',
      ]);
    });

    it('reads the files again when a job it saw running finishes', async () => {
      await open(true);

      await send(running('C', 16.3), job('C', 'finished'));

      expectFiles().flush(three);
      expectFolders().flush([]);
      await settle();
      expect(diskSpace).toHaveBeenCalledTimes(1);
      expect(jobLines()).toEqual(['C 160+140 finished']);
    });

    it('reads nothing for a job first seen finished or a failed one', async () => {
      await open(true);

      await send(job('A', 'finished'), running('B', 5), job('B', 'failed', { error: 'ERROR: video unavailable' }));

      http.expectNone(request => request.url.endsWith('/StreamStorage/files'));
      http.expectNone(request => request.url.endsWith('/StreamStorage/folders'));
      expect(diskSpace).not.toHaveBeenCalled();
      expect(jobLines()).toEqual(['B 160+140 failed: ERROR: video unavailable', 'A 160+140 finished']);
      expect(fixture.nativeElement.querySelector('.jobs .job')!.getAttribute('title')).toBe('ERROR: video unavailable');
    });

    it('drops a job the stream says was dropped from the queue (R98)', async () => {
      await open();
      await send(running('a', 16.3), job('b', 'queued'));

      stream().event('dropped', { id: 'b' });
      stream().event('dropped', { id: 'unknown' });
      await settle();

      expect(jobLines()).toEqual(['a 160+140 file 1 of 2 · 16.3% of 190.70KiB at 1.86MiB/s · 00:00 left']);
      expect(status()).toBe('3 files · 1 downloading');
    });

    it('sums up the jobs in the bottom bar', async () => {
      await open();

      await send(running('C', 16.3), job('D', 'queued'), job('E', 'queued'));
      expect(status()).toBe('3 files · 1 downloading · 2 waiting');

      await send(job('C', 'finished'), job('D', 'failed'), job('E', 'failed'));
      expectFiles().flush(three);
      stream().done();
      await settle();

      expect(status()).toBe('3 files');
      expect(stream().closed).toBeTrue();

      fixture.componentInstance.refresh();
      expectFiles().flush(three);
      stream().onerror!();
      await settle();

      expect(status()).toBe('3 files · Downloads stream failed.');
    });

    it('opens the stream again on Refresh and closes it on leaving', async () => {
      await open();
      const first = stream();
      const opened = streams.length;
      await send(running('A', 10));

      fixture.componentInstance.refresh();
      expectFiles().flush(three);
      await settle();

      expect(first.closed).toBeTrue();
      expect(streams.length).toBe(opened + 1);
      expect(jobLines()).toEqual([]);

      await send(job('B', 'queued'));
      expect(jobLines()).toEqual(['B 160+140 waiting']);

      fixture.destroy();
      expect(stream().closed).toBeTrue();
    });
  });

  describe('sort and filters', () => {
    const MB = 1024 * 1024;
    const kept = (name: string, folderKind: string, contentType: string, sizeMb: number, day: number): DownloadedFileItem => ({
      name, path: name, sizeBytes: sizeMb * MB, modifiedAtUtc: new Date(2026, 11, day, 12).toISOString(),
      contentType, isPlayable: true, folderKind,
    });
    const twelve = [
      kept('m1', 'merge', 'video/mp4', 200, 5),
      kept('m2', 'merge', 'video/mp4', 300, 6),
      kept('m3', 'merge', 'video/mp4', 400, 7),
      kept('m4', 'merge', 'video/mp4', 500, 1),
      kept('m5', 'merge', 'video/mp4', 50, 8),
      ...[1, 2, 3, 4, 5, 6, 7].map(day => kept(`a${day}`, 'audio', 'video/webm', 5, day)),
    ];

    const load = async (files: DownloadedFileItem[]) => {
      fixture.componentInstance.refresh();
      http.expectOne(request => request.url.endsWith('/StreamStorage/files')).flush(files);
      await settle();
    };
    const field = (label: string) => Array.from<HTMLElement>(fixture.nativeElement.querySelectorAll('mat-form-field'))
      .find(element => element.querySelector('mat-label')?.textContent?.trim() === label)!;
    const pick = async (label: string, option: string) => {
      field(label).querySelector<HTMLElement>('.mat-mdc-select-trigger')!.click();
      await settle();
      Array.from<HTMLElement>(document.querySelectorAll('mat-option'))
        .find(element => element.textContent!.trim() === option)!.click();
      await settle();
    };
    const options = async (label: string) => {
      field(label).querySelector<HTMLElement>('.mat-mdc-select-trigger')!.click();
      await settle();
      const texts = Array.from<HTMLElement>(document.querySelectorAll('mat-option')).map(element => element.textContent!.trim());
      document.querySelector<HTMLElement>('.cdk-overlay-backdrop')!.click();
      await settle();
      return texts;
    };
    const day = async (label: string, value: string) => {
      const input = field(label).querySelector<HTMLInputElement>('input')!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
      await settle();
    };
    const sortBy = async (label: string) => {
      Array.from<HTMLElement>(fixture.nativeElement.querySelectorAll('th button'))
        .find(button => button.textContent!.trim().startsWith(label))!.click();
      await settle();
    };
    const status = () => fixture.componentInstance.statusMessage();
    const page = () => fixture.nativeElement.textContent as string;
    const button = (label: string) => Array.from<HTMLButtonElement>(fixture.nativeElement.querySelectorAll('button'))
      .find(element => element.textContent!.trim() === label);

    beforeEach(async () => {
      await load(twelve);
    });

    it('applies every filter together and counts the files shown', async () => {
      await pick('Type', 'merge video/mp4');
      expect(status()).toBe('5 of 12 files');

      await pick('Size', '100 MB - 1 GB');
      await day('From', '2026-12-03');

      expect(names()).toEqual(['m3', 'm2', 'm1']);
      expect(status()).toBe('3 of 12 files');
    });

    it('offers any type and the types present', async () => {
      expect(await options('Type')).toEqual(['Any type', 'audio video/webm', 'merge video/mp4']);
    });

    it('says when nothing matches; Clear filters lists everything again and keeps the sort', async () => {
      await sortBy('Name');
      await pick('Size', 'Over 1 GB');

      expect(names()).toEqual([]);
      expect(page()).toContain('No files match the filters.');
      expect(status()).toBe('0 of 12 files');

      button('Clear filters')!.click();
      await settle();

      expect(names()).toEqual(['a1', 'a2', 'a3', 'a4', 'a5', 'a6', 'a7', 'm1', 'm2', 'm3', 'm4', 'm5']);
      expect(status()).toBe('12 files');
      expect(button('Clear filters')).toBeUndefined();
    });

    it('says when From is after To', async () => {
      await day('From', '2026-12-09');
      await day('To', '2026-12-01');

      expect(names()).toEqual([]);
      expect(page()).toContain('From is after To.');
    });

    it('on a phone names a sort on a hidden column and offers newest first', async () => {
      await sortBy('Type');
      screen.set('phone');
      await settle();

      expect(page()).toContain('Sorted by type ▲');

      button('Newest first')!.click();
      await settle();

      expect(fixture.componentInstance.view.sortKey).toBeNull();
      expect(names()[0]).toBe('m5');
      expect(page()).not.toContain('Sorted by');
    });

    it('shows no sort note on a phone for a column it shows', async () => {
      await sortBy('Size');
      screen.set('phone');
      await settle();

      expect(page()).not.toContain('Sorted by');
    });

    it('keeps the filter row while Refresh loads', async () => {
      await pick('Type', 'merge video/mp4');

      fixture.componentInstance.refresh();
      fixture.detectChanges();

      expect(field('Type')?.textContent).toContain('merge video/mp4');

      http.expectOne(request => request.url.endsWith('/StreamStorage/files')).flush(twelve);
      await settle();
    });

    it('keeps the sort and filters when the page is opened again', async () => {
      await sortBy('Size');
      await pick('Type', 'merge video/mp4');
      fixture.destroy();

      fixture = TestBed.createComponent(DownloadsListComponent);
      fixture.detectChanges();
      http.expectOne(request => request.url.endsWith('/StreamStorage/files')).flush(twelve);
      expectMe().flush(me(true));
      await settle();

      expect(names()).toEqual(['m4', 'm3', 'm2', 'm1', 'm5']);
      expect(field('Type').textContent).toContain('merge video/mp4');
    });

    it('keeps the sort and filters after a delete and Refresh; the type choices follow the list', async () => {
      await sortBy('Size');
      await pick('Type', 'merge video/mp4');

      rows()[0].querySelector<HTMLButtonElement>('button.delete')!.click();
      await settle();
      Array.from(dialog()!.querySelectorAll('button')).find(element => element.textContent!.trim() === 'Delete')!.click();
      await settle();
      http.expectOne(request => request.method === 'DELETE').flush(null, { status: 204, statusText: 'No Content' });
      await settle();
      expect(names()).toEqual(['m3', 'm2', 'm1', 'm5']);

      await load([...twelve.filter(file => file.name !== 'm4'), kept('v1', 'video', 'video/webm', 700, 9)]);

      expect(names()).toEqual(['m3', 'm2', 'm1', 'm5']);
      expect(await options('Type')).toEqual(['Any type', 'audio video/webm', 'merge video/mp4', 'video video/webm']);
    });
  });
});
