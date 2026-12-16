import { Component } from '@angular/core';
import { PortalModule } from '@angular/cdk/portal';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideNoopAnimations } from '@angular/platform-browser/animations';

import { AppModule } from '../app.module';
import { BottomBar } from '../bottom-bar';
import { DownloadedFileItem } from '../service/reelnest-api.service';
import { DownloadsListComponent } from './downloads-list.component';
import { fakeScreenSize } from '../testing/fake-screen-size';
import { EVENT_SOURCE } from '../search-stream';
import { FakeStream } from '../testing/fake-stream';

/** The bottom bar, as `AppComponent` shows it. */
@Component({
  template: `<footer><ng-template [cdkPortalOutlet]="bottomBar.content()" /></footer>`,
  standalone: false
})
class BottomBarHostComponent {
  constructor(readonly bottomBar: BottomBar) {}
}

const file = (name: string): DownloadedFileItem => ({
  name, path: `id/${name}`, sizeBytes: 2048, modifiedAtUtc: '2026-12-01T10:00:00Z', contentType: 'video/mp4', folderKind: '', isPlayable: true,
});

describe('DownloadsListComponent removing empty folders (R39)', () => {
  let fixture: ComponentFixture<DownloadsListComponent>;
  let bar: ComponentFixture<BottomBarHostComponent>;
  let http: HttpTestingController;
  let screen: ReturnType<typeof fakeScreenSize>;

  beforeEach(async () => {
    screen = fakeScreenSize('desktop');
    await TestBed.configureTestingModule({
      imports: [AppModule, PortalModule],
      declarations: [BottomBarHostComponent],
      providers: [
        provideNoopAnimations(), provideHttpClientTesting(), screen.provider,
        { provide: EVENT_SOURCE, useValue: (url: string) => new FakeStream(url) as unknown as EventSource },
      ],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
    http.expectOne('config.json').flush({});
    bar = TestBed.createComponent(BottomBarHostComponent);
    fixture = TestBed.createComponent(DownloadsListComponent);
    fixture.detectChanges();
    http.expectOne(request => request.url.endsWith('/StreamStorage/files')).flush([file('a.mp4'), file('b.m4a')]);
    http.expectOne(request => request.url.endsWith('/Account/me')).flush({ id: 'o', name: 'Owner', admin: true, mode: 'local' });
    fixture.detectChanges();
    bar.detectChanges();
  });

  afterEach(() => TestBed.inject(MatDialog).closeAll());

  const settle = async () => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    bar.detectChanges();
  };
  const host = () => fixture.nativeElement as HTMLElement;
  const footer = () => bar.nativeElement as HTMLElement;
  const button = () => footer().querySelector<HTMLButtonElement>('button.clean')!;
  const status = () => footer().querySelector('.status')!.textContent!.trim();
  const dialog = () => document.querySelector<HTMLElement>('mat-dialog-container');
  const rows = () => host().querySelectorAll('tr[mat-row]').length;

  const askToClean = async () => {
    button().click();
    await settle();
  };
  const press = async (label: string) => {
    Array.from(dialog()!.querySelectorAll('button')).find(element => element.textContent!.trim() === label)!.click();
    await settle();
  };
  const expectClean = () => http.expectOne(request =>
    request.method === 'DELETE' && request.url.endsWith('/StreamStorage/empty-folders'));

  it('asks first, saying only empty folders go, and sends nothing on Cancel', async () => {
    await askToClean();
    expect(dialog()?.textContent).toContain('empty folders');
    expect(dialog()?.textContent).toContain('description.md');

    await press('Cancel');

    expect(dialog()).toBeNull();
    http.verify();
  });

  it('sends nothing when the dialog is closed with Escape', async () => {
    await askToClean();

    const escape = new KeyboardEvent('keydown', { key: 'Escape', bubbles: true });
    Object.defineProperty(escape, 'keyCode', { get: () => 27 });
    document.body.dispatchEvent(escape);
    await settle();

    expect(dialog()).toBeNull();
    http.verify();
  });

  it('sends nothing when the dialog is dismissed by a click outside', async () => {
    await askToClean();

    document.querySelector<HTMLElement>('.cdk-overlay-backdrop')!.click();
    await settle();

    expect(dialog()).toBeNull();
    http.verify();
  });

  for (const [removed, message] of [[3, 'Removed 3 empty folders'], [1, 'Removed 1 empty folder'], [0, 'No empty folders']] as const) {
    it(`says "${message}" after removing ${removed}`, async () => {
      await askToClean();
      await press('Remove');

      expectClean().flush({ removed });
      await settle();

      expect(status()).toContain(message);
      expect(status()).toContain('2 files');
    });
  }

  it('names the button in full on a tablet and a desktop, shorter on a phone', () => {
    expect(button().textContent!.trim()).toBe('Remove empty folders');
    screen.set('tablet');
    bar.detectChanges();
    expect(button().textContent!.trim()).toBe('Remove empty folders');

    screen.set('phone');
    fixture.detectChanges();
    bar.detectChanges();

    expect(button().textContent!.trim()).toBe('Clean folders');
  });

  it('forgets the result of a clean once a file is deleted', async () => {
    await askToClean();
    await press('Remove');
    expectClean().flush({ removed: 3 });
    await settle();

    host().querySelector<HTMLButtonElement>('button.delete')!.click();
    await settle();
    await press('Delete');
    http.expectOne(request => request.method === 'DELETE' && request.url.includes('/StreamStorage/files?path='))
      .flush(null, { status: 204, statusText: 'No Content' });
    await settle();

    expect(status()).toBe('1 file');
  });

  it('disables the button while removing', async () => {
    await askToClean();
    await press('Remove');

    expect(button().disabled).toBeTrue();

    expectClean().flush({ removed: 0 });
    await settle();
    expect(button().disabled).toBeFalse();
  });

  it('shows why removing failed and keeps the list', async () => {
    await askToClean();
    await press('Remove');

    expectClean().flush(null, { status: 500, statusText: 'Error' });
    await settle();

    expect(host().querySelector('.error')?.textContent).toContain('Could not remove the empty folders.');
    expect(rows()).toBe(2);
  });
});
