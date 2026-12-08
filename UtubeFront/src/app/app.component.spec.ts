import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, RouterModule } from '@angular/router';
import { PortalModule } from '@angular/cdk/portal';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { AppComponent } from './app.component';
import { DiskSpaceRefresh } from './disk-space-refresh';

const total = 520874881024;
const free = 421308223488;

describe('AppComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        RouterModule.forRoot([{ path: '', children: [] }, { path: 'downloads', children: [] }]),
        PortalModule, MatToolbarModule, MatButtonModule,
      ],
      declarations: [AppComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
  });

  /** The app as it opens: created, then the first page reached. */
  async function openApp() {
    const fixture = TestBed.createComponent(AppComponent);
    const http = TestBed.inject(HttpTestingController);
    const shell: HTMLElement = fixture.nativeElement;
    const goTo = async (url: string) => {
      await TestBed.inject(Router).navigateByUrl(url);
      fixture.detectChanges();
    };
    const answer = (body: object, status = 200) => {
      http.expectOne(request => request.url.endsWith('/StreamStorage/space'))
        .flush(body, { status, statusText: String(status) });
      fixture.detectChanges();
    };
    await goTo('/');
    return { shell, goTo, answer, space: () => shell.querySelector<HTMLElement>('.top-bar .disk-space') };
  }

  it('shows the page between a top bar and a bottom bar', () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    const shell: HTMLElement = fixture.nativeElement;

    const topBar = shell.querySelector('.top-bar')!;
    expect(topBar.textContent).toContain('UDownload');
    expect(Array.from(topBar.querySelectorAll('a'), a => a.textContent?.trim()))
      .toEqual(['Home', 'Video search', 'Playlist search', 'Channel search', 'Paste URL', 'Formats', 'Downloaded files', 'Player']);
    expect(topBar.querySelectorAll('a')[1].getAttribute('href')).toBe('/video-search');
    expect(topBar.querySelector('button.theme-switch')).not.toBeNull();

    const parts = Array.from(shell.querySelectorAll('.top-bar, main router-outlet, .bottom-bar'));
    expect(parts.map(part => part.className.split(' ')[0] || part.tagName.toLowerCase()))
      .toEqual(['top-bar', 'router-outlet', 'bottom-bar']);
  });

  it('shows the free disk space left of the theme switch, used space in the tooltip', async () => {
    const app = await openApp();

    app.answer({ totalBytes: total, freeBytes: free });

    expect(app.space()?.textContent?.trim()).toBe('392 GB free of 485 GB');
    expect(app.space()?.title).toBe('93 GB used');
    expect(app.space()?.nextElementSibling?.classList).toContain('theme-switch');
  });

  it('says 0 B free on a full disk', async () => {
    const app = await openApp();

    app.answer({ totalBytes: total, freeBytes: 0 });

    expect(app.space()?.textContent?.trim()).toBe('0 B free of 485 GB');
  });

  it('shows no disk space when the call fails', async () => {
    const app = await openApp();

    app.answer({}, 404);

    expect(app.space()).toBeNull();
    expect(app.shell.querySelector('.top-bar button.theme-switch')).not.toBeNull();
  });

  it('asks for the disk space again on another page', async () => {
    const app = await openApp();
    app.answer({ totalBytes: total, freeBytes: free });

    await app.goTo('/downloads');
    app.answer({ totalBytes: total, freeBytes: 0 });

    expect(app.space()?.textContent?.trim()).toBe('0 B free of 485 GB');
  });

  it('asks again when the current page is chosen again', async () => {
    const app = await openApp();
    app.answer({ totalBytes: total, freeBytes: free });

    await app.goTo('/');
    app.answer({ totalBytes: total, freeBytes: 0 });

    expect(app.space()?.textContent?.trim()).toBe('0 B free of 485 GB');
  });

  it('asks again when a page requests it', async () => {
    const app = await openApp();
    app.answer({ totalBytes: total, freeBytes: free });

    TestBed.inject(DiskSpaceRefresh).request();
    app.answer({ totalBytes: total, freeBytes: 0 });

    expect(app.space()?.textContent?.trim()).toBe('0 B free of 485 GB');
  });
});
