import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, RouterModule } from '@angular/router';
import { PortalModule } from '@angular/cdk/portal';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatMenuModule } from '@angular/material/menu';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { AppComponent } from './app.component';
import { DiskSpaceRefresh } from './disk-space-refresh';
import { fakeScreenSize } from './testing/fake-screen-size';

const total = 520874881024;
const free = 421308223488;

const pages = ['Home', 'Video search', 'Playlist search', 'Channel search', 'Paste URL', 'Formats', 'Downloaded files', 'Player'];

describe('AppComponent', () => {
  let screen: ReturnType<typeof fakeScreenSize>;

  beforeEach(async () => {
    screen = fakeScreenSize('desktop');
    await TestBed.configureTestingModule({
      imports: [
        RouterModule.forRoot([{ path: '', children: [] }, { path: 'downloads', children: [] }, { path: 'profiles', children: [] }]),
        PortalModule, MatToolbarModule, MatButtonModule, MatMenuModule,
      ],
      declarations: [AppComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideNoopAnimations(), screen.provider],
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
    const answerMe = (body: object, status = 200) => {
      http.expectOne(request => request.url.endsWith('/Account/me'))
        .flush(body, { status, statusText: String(status) });
      fixture.detectChanges();
    };
    const answerProfiles = (body: object, status = 200) => {
      http.expectOne(request => request.url.endsWith('/Profiles'))
        .flush(body, { status, statusText: String(status) });
      fixture.detectChanges();
    };
    await goTo('/');
    return {
      fixture, shell, goTo, answer, answerMe, answerProfiles,
      space: () => shell.querySelector<HTMLElement>('.top-bar .disk-space'),
      user: () => shell.querySelector<HTMLElement>('.top-bar .current-user'),
      profile: () => shell.querySelector<HTMLButtonElement>('.top-bar .profile-button'),
    };
  }

  it('shows the page between a top bar and a bottom bar', () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    const shell: HTMLElement = fixture.nativeElement;

    const topBar = shell.querySelector('.top-bar')!;
    expect(topBar.textContent).toContain('UDownload');
    expect(Array.from(topBar.querySelectorAll('a'), a => a.textContent?.trim()))
      .toEqual(pages);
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

  it('shows the Owner left of the disk space, with no sign-in or sign-out in none mode', async () => {
    const app = await openApp();

    app.answerMe({ id: '00000000-0000-0000-0000-000000000001', name: 'Owner', admin: true, mode: 'none' });
    app.answer({ totalBytes: total, freeBytes: free });

    expect(app.user()?.textContent?.trim()).toBe('Owner');
    expect(app.user()?.title).toBe('Owner, admin; no sign-in in none mode');
    expect(app.user()?.nextElementSibling?.classList).toContain('disk-space');
    expect(app.shell.querySelector('.top-bar')?.textContent).not.toMatch(/sign (in|out)/i);
  });

  it('shows no user when the call fails, and the page still works', async () => {
    const app = await openApp();

    app.answerMe({}, 500);

    expect(app.user()).toBeNull();
    expect(app.shell.querySelectorAll('.top-bar nav a').length).toBe(8);
    expect(app.shell.querySelector('.top-bar button.theme-switch')).not.toBeNull();
  });

  const owner = { id: '00000000-0000-0000-0000-000000000001', name: 'Owner', admin: true, mode: 'none' };
  const profileMenuItems = () => Array.from(document.querySelectorAll<HTMLElement>('.profile-menu [mat-menu-item]'));
  const openProfileMenu = async (app: Awaited<ReturnType<typeof openApp>>) => {
    app.profile()!.click();
    await app.fixture.whenStable();
    app.fixture.detectChanges();
  };

  it('shows the current profile right of the user, left of the disk space and the theme switch', async () => {
    const app = await openApp();

    app.answerMe(owner);
    app.answer({ totalBytes: total, freeBytes: free });
    app.answerProfiles([
      { id: 'a', name: 'Default', current: true },
      { id: 'b', name: 'Kids', current: false },
    ]);

    expect(app.profile()?.textContent?.trim()).toBe('Default');
    const order = [app.user(), app.profile(), app.space(), app.shell.querySelector('.top-bar .theme-switch')];
    expect(order.every(element => element !== null)).toBeTrue();
    expect(app.user()?.nextElementSibling).toBe(app.profile());
    expect(app.profile()?.nextElementSibling).toBe(app.space());
    expect(app.space()?.nextElementSibling).toBe(order[3]);

    await openProfileMenu(app);

    expect(profileMenuItems().map(item => item.textContent?.trim())).toEqual(['✓ Default', 'Manage profiles']);
  });

  it('opens /profiles from Manage profiles and closes the menu', async () => {
    const app = await openApp();
    app.answerProfiles([{ id: 'a', name: 'Default', current: true }]);
    await openProfileMenu(app);

    profileMenuItems()[1].click();
    await app.fixture.whenStable();
    app.fixture.detectChanges();

    expect(TestBed.inject(Router).url).toBe('/profiles');
    expect(profileMenuItems().length).toBe(0);
  });

  it("on a phone shows the profile's initial, the full name in the title and label", async () => {
    screen.set('phone');
    const app = await openApp();

    app.answerProfiles([{ id: 'a', name: 'kids', current: true }]);
    expect(app.profile()?.textContent?.trim()).toBe('K');
    expect(app.profile()?.title).toContain('kids');
    expect(app.profile()?.getAttribute('aria-label')).toContain('kids');
  });

  it('on a phone shows a first character that is not a letter as it is', async () => {
    screen.set('phone');
    const app = await openApp();

    app.answerProfiles([{ id: 'a', name: '2nd room', current: true }]);
    expect(app.profile()?.textContent?.trim()).toBe('2');
    expect(app.profile()?.title).toContain('2nd room');
  });

  it('keeps a Profiles button with Manage profiles when the call fails, and the rest of the top bar still works', async () => {
    const app = await openApp();

    app.answerMe(owner);
    app.answerProfiles({}, 500);
    app.answer({ totalBytes: total, freeBytes: free });

    expect(app.profile()?.textContent?.trim()).toBe('Profiles');
    await openProfileMenu(app);
    expect(profileMenuItems().map(item => item.textContent?.trim())).toEqual(['Manage profiles']);
    expect(app.user()?.textContent?.trim()).toBe('Owner');
    expect(app.space()).not.toBeNull();
    expect(app.shell.querySelectorAll('.top-bar nav a').length).toBe(8);
    expect(app.shell.querySelector('.top-bar button.theme-switch')).not.toBeNull();
  });

  for (const size of ['desktop', 'tablet'] as const) {
    it(`shows the page links inline and no menu button on a ${size}`, async () => {
      screen.set(size);
      const app = await openApp();

      expect(app.shell.querySelectorAll('.top-bar nav a').length).toBe(8);
      expect(app.shell.querySelector('.top-bar .menu-button')).toBeNull();
    });
  }

  describe('on a phone', () => {
    beforeEach(() => screen.set('phone'));

    const menuItems = () => Array.from(document.querySelectorAll<HTMLAnchorElement>('.page-menu a[mat-menu-item]'));

    async function openMenu() {
      const app = await openApp();
      app.shell.querySelector<HTMLButtonElement>('.top-bar .menu-button')!.click();
      await app.fixture.whenStable();
      app.fixture.detectChanges();
      return app;
    }

    it('hides the inline links behind a menu button', async () => {
      const app = await openApp();

      expect(app.shell.querySelector('.top-bar nav')).toBeNull();
      expect(app.shell.querySelector('.top-bar .menu-button')).not.toBeNull();
    });

    it('opens a menu with every page, the current one marked', async () => {
      await openMenu();

      expect(menuItems().map(a => a.textContent?.trim())).toEqual(pages);
      expect(menuItems().filter(a => a.classList.contains('active')).map(a => a.textContent?.trim())).toEqual(['Home']);
    });

    it('goes to the page picked and closes the menu', async () => {
      const app = await openMenu();

      menuItems()[6].click();
      await app.fixture.whenStable();
      app.fixture.detectChanges();

      expect(TestBed.inject(Router).url).toBe('/downloads');
      expect(menuItems().length).toBe(0);
    });
  });
});
