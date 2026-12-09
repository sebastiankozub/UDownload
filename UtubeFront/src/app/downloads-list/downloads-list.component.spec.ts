import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideNoopAnimations } from '@angular/platform-browser/animations';

import { AppModule } from '../app.module';
import { formatFileSize } from '../formatting';
import { DownloadedFileItem } from '../service/utube.service';
import { DownloadsListComponent } from './downloads-list.component';
import { fakeScreenSize } from '../testing/fake-screen-size';

const file = (name: string, isPlayable: boolean): DownloadedFileItem => ({
  name, path: `V [id]/${name}`, sizeBytes: 2048, modifiedAtUtc: '2026-12-01T10:00:00Z', contentType: 'video/mp4', isPlayable,
});

describe('DownloadsListComponent', () => {
  let fixture: ComponentFixture<DownloadsListComponent>;
  let http: HttpTestingController;
  let screen: ReturnType<typeof fakeScreenSize>;

  beforeEach(async () => {
    screen = fakeScreenSize('desktop');
    await TestBed.configureTestingModule({
      imports: [AppModule],
      providers: [provideNoopAnimations(), provideHttpClientTesting(), screen.provider],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
    http.expectOne('config.json').flush({});
    fixture = TestBed.createComponent(DownloadsListComponent);
    fixture.detectChanges();
    http.expectOne(request => request.url.endsWith('/StreamStorage/files'))
      .flush([file('a #1.mp4', true), file('b.part', false)]);
    fixture.detectChanges();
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
});

