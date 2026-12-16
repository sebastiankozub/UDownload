import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, RouterModule } from '@angular/router';
import { PortalModule } from '@angular/cdk/portal';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatMenuModule } from '@angular/material/menu';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { AppComponent } from './app.component';
import { ConfirmClearQueueDialogComponent } from './confirm-clear-queue-dialog.component';
import { DiskSpaceRefresh } from './disk-space-refresh';
import { fakeScreenSize } from './testing/fake-screen-size';
import { PAGE_LOAD } from './page-load';
import { ColourTheme, DownloadJob } from './service/reelnest-api.service';
import { applyColours, colourThemeKey, shownColoursKey } from './theme';
import { themeColours } from './theme-colours';

const total = 520874881024;
const free = 421308223488;

const pages = ['Home', 'Video search', 'Playlist search', 'Channel search', 'Paste URL', 'Formats', 'Downloaded files', 'Player'];

describe('AppComponent', () => {
  let screen: ReturnType<typeof fakeScreenSize>;
  let loads: string[];

  beforeEach(async () => {
    screen = fakeScreenSize('desktop');
    loads = [];
    await TestBed.configureTestingModule({
      imports: [
        RouterModule.forRoot([{ path: '', children: [] }, { path: 'downloads', children: [] }, { path: 'profiles', children: [] }, { path: 'sign-in', children: [] }]),
        PortalModule, MatToolbarModule, MatButtonModule, MatMenuModule, MatDialogModule,
      ],
      declarations: [AppComponent, ConfirmClearQueueDialogComponent],
      providers: [
        provideHttpClient(), provideHttpClientTesting(), provideNoopAnimations(), screen.provider,
        { provide: PAGE_LOAD, useValue: (url: string) => loads.push(url) },
      ],
    }).compileComponents();
  });

  /** The app as it opens: created, then the first page reached. */
  async function openApp(page = '/') {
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
    const answerThemes = (body: object, status = 200) => {
      http.expectOne(request => request.url.endsWith('/Themes'))
        .flush(body, { status, statusText: String(status) });
      fixture.detectChanges();
    };
    await goTo(page);
    return {
      fixture, shell, goTo, answer, answerMe, answerProfiles, answerThemes, http,
      space: () => shell.querySelector<HTMLElement>('.top-bar .disk-space'),
      user: () => shell.querySelector<HTMLElement>('.top-bar .current-user'),
      profile: () => shell.querySelector<HTMLButtonElement>('.top-bar .profile-button'),
      signOut: () => shell.querySelector<HTMLButtonElement>('.top-bar button.sign-out'),
    };
  }

  it('shows the page between a top bar and a bottom bar', () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    const shell: HTMLElement = fixture.nativeElement;

    const topBar = shell.querySelector('.top-bar')!;
    expect(topBar.querySelector('.app-name')?.textContent?.trim()).toBe('ReelNest');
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

  describe('signing in and out (AUTH-11)', () => {
    const ann = { id: 'a', name: 'Ann', admin: false, mode: 'local' };

    it('example 9: in local mode shows the user and Sign out at the right end', async () => {
      const app = await openApp();

      app.answerMe(ann);
      app.answer({ totalBytes: total, freeBytes: free });

      expect(app.user()?.textContent?.trim()).toBe('Ann');
      expect(app.user()?.title).toBe('Ann');
      expect(app.signOut()?.textContent?.trim()).toBe('Sign out');
      expect(app.shell.querySelector('.top-bar .theme-switch')?.nextElementSibling).toBe(app.signOut());
    });

    it('example 9: on the sign-in page shows only the app name and the theme switch', async () => {
      const app = await openApp('/sign-in?returnUrl=%2Fdownloads');

      app.answerMe({}, 401);

      expect(app.http.match(request => request.url.endsWith('/StreamStorage/space')).length).toBe(0);
      expect(app.http.match(request => request.url.endsWith('/Profiles')).length).toBe(0);
      expect(app.shell.querySelector('.top-bar nav')).toBeNull();
      expect(app.shell.querySelector('.top-bar .menu-button')).toBeNull();
      expect(app.profile()).toBeNull();
      expect(app.space()).toBeNull();
      expect(app.user()).toBeNull();
      expect(app.signOut()).toBeNull();
      expect(app.shell.querySelector('.top-bar .app-name')?.textContent).toContain('ReelNest');
      expect(app.shell.querySelector('.top-bar button.theme-switch')).not.toBeNull();
    });

    it('example 9: on the sign-in page shows no menu button on a phone either', async () => {
      screen.set('phone');
      const app = await openApp('/sign-in');

      expect(app.shell.querySelector('.top-bar .menu-button')).toBeNull();
    });

    for (const status of [204, 500]) {
      it(`example 10: Sign out ${status === 204 ? 'signs out' : 'fails'} and loads the sign-in page afresh (R64)`, async () => {
        const app = await openApp();
        app.answerMe(ann);

        app.signOut()!.click();
        const call = app.http.expectOne(request => request.method === 'POST' && request.url.endsWith('/Account/signout'));
        expect(call.request.body).toEqual({});
        expect(loads).withContext('not before the API has answered').toEqual([]);
        call.flush(null, { status, statusText: String(status) });

        expect(loads).toEqual(['/sign-in']);
      });
    }
  });

  describe('the Users link (USER-8)', () => {
    const links = (app: Awaited<ReturnType<typeof openApp>>) =>
      Array.from(app.shell.querySelectorAll<HTMLAnchorElement>('.top-bar nav a'));

    it('example 1: shows Users last for an admin in local mode (R65)', async () => {
      const app = await openApp();

      app.answerMe({ id: 'a', name: 'Ann', admin: true, mode: 'local' });

      expect(links(app).map(a => a.textContent?.trim())).toEqual([...pages, 'Themes', 'Users']);
      expect(links(app)[pages.length + 1].getAttribute('href')).toBe('/users');
    });

    const others: [string, object, number][] = [
      ['a member in local mode', { id: 'b', name: 'Bob', admin: false, mode: 'local' }, 200],
      ['an unknown user (the call fails)', {}, 500],
    ];
    for (const [who, me, status] of others) {
      it(`example 1: shows no Users for ${who} (R65)`, async () => {
        const app = await openApp();

        app.answerMe(me, status);

        expect(links(app).map(a => a.textContent?.trim())).toEqual(pages);
      });
    }

    it('example 1: lists Users in the phone menu for an admin in local mode', async () => {
      screen.set('phone');
      const app = await openApp();
      app.answerMe({ id: 'a', name: 'Ann', admin: true, mode: 'local' });

      app.shell.querySelector<HTMLButtonElement>('.top-bar .menu-button')!.click();
      await app.fixture.whenStable();
      app.fixture.detectChanges();

      expect(Array.from(document.querySelectorAll('.page-menu a[mat-menu-item]'), a => a.textContent?.trim()))
        .toEqual([...pages, 'Themes', 'Users']);
    });
  });

  describe('the Themes link (UI-5)', () => {
    const links = (app: Awaited<ReturnType<typeof openApp>>) =>
      Array.from(app.shell.querySelectorAll<HTMLAnchorElement>('.top-bar nav a'), a => [a.textContent?.trim(), a.getAttribute('href')]);
    const pageLinks = pages.map(page => jasmine.arrayContaining([page]));

    it('example 13: shows Themes for the Owner in none mode, without Users', async () => {
      const app = await openApp();

      app.answerMe({ id: '00000000-0000-0000-0000-000000000001', name: 'Owner', admin: true, mode: 'none' });

      expect(links(app)).toEqual([...pageLinks, ['Themes', '/themes']]);
    });

    it('example 13: shows Themes before Users for an admin in local mode', async () => {
      const app = await openApp();

      app.answerMe({ id: 'a', name: 'Ann', admin: true, mode: 'local' });

      expect(links(app).slice(pages.length)).toEqual([['Themes', '/themes'], ['Users', '/users']]);
    });

    it('example 13: shows no Themes for a member', async () => {
      const app = await openApp();

      app.answerMe({ id: 'b', name: 'Bob', admin: false, mode: 'local' });

      expect(links(app).length).toBe(pages.length);
    });
  });

  describe('colour themes (UI-5, UI-7)', () => {
    const theme = (id: string, name: string, primary: string, more: Partial<ColourTheme> = {}): ColourTheme =>
      ({ id, name, primary, tertiary: '#ff0000', builtIn: true, enabled: true, default: false, ...more });
    const themes = [
      theme('azure', 'Azure', '#0080ff'),
      theme('green', 'Green', '#00ff00'),
      theme('rose', 'Rose', '#ff0080'),
      theme('violet', 'Violet', '#8000ff', { enabled: false }),
    ];
    const withDefault = (id: string) => themes.map(t => ({ ...t, default: t.id === id }));
    const primaryShown = () => document.documentElement.style.getPropertyValue('--mat-sys-primary');
    const primaryOf = (t: ColourTheme) => themeColours(t.primary, t.tertiary)['--mat-sys-primary'];
    const menuItems = () => Array.from(document.querySelectorAll<HTMLButtonElement>('.colour-theme-menu [mat-menu-item]'));
    const openMenu = async (app: Awaited<ReturnType<typeof openApp>>) => {
      app.shell.querySelector<HTMLButtonElement>('.top-bar .colour-theme-button')!.click();
      await app.fixture.whenStable();
      app.fixture.detectChanges();
    };

    afterEach(() => {
      localStorage.removeItem(colourThemeKey);
      localStorage.removeItem(shownColoursKey);
      applyColours(null, document.documentElement.style);
    });

    const profile = (id: string, name: string, current: boolean, themeId: string | null = null) => ({ id, name, current, themeId });
    const tick = async (app: Awaited<ReturnType<typeof openApp>>) => {
      await app.fixture.whenStable();
      app.fixture.detectChanges();
    };

    it('UI-7 example 5: shows the current profile\'s theme and saves its seeds for the next start', async () => {
      const app = await openApp();
      app.answerThemes(withDefault('green'));
      app.answerProfiles([profile('a', 'Home', true, 'rose'), profile('b', 'Kids', false, 'azure')]);

      expect(primaryShown()).toBe(primaryOf(themes[2]));
      expect(JSON.parse(localStorage.getItem(shownColoursKey)!)).toEqual({ primary: '#ff0080', tertiary: '#ff0000' });
    });

    for (const [themeId, why] of [[null, 'none'], ['violet', 'a disabled theme'], ['deleted-own', 'a deleted theme']] as const) {
      it(`UI-7 example 5: a profile with ${why} shows the default theme, ticked in the menu`, async () => {
        const app = await openApp();
        app.answerProfiles([profile('a', 'Home', true, themeId)]);
        app.answerThemes(withDefault('green'));

        expect(primaryShown()).toBe(primaryOf(themes[1]));
        await openMenu(app);
        expect(menuItems().map(item => item.textContent?.trim())).toEqual(['Azure', '✓ Green', 'Rose']);
      });
    }

    it('UI-7 example 6: picking in the menu sets the current profile\'s theme, then shows what the API answers', async () => {
      const app = await openApp();
      app.answerThemes(withDefault('green'));
      app.answerProfiles([profile('a', 'Home', true)]);
      const scheme = document.documentElement.style.colorScheme;

      await openMenu(app);
      menuItems()[2].click();
      await tick(app);
      const put = app.http.expectOne(request => request.method === 'PUT' && request.url.endsWith('/Profiles/a/theme'));
      expect(put.request.body).toEqual({ themeId: 'rose' });
      put.flush(profile('a', 'Home', true, 'rose'));
      app.fixture.detectChanges();
      app.answerProfiles([profile('a', 'Home', true, 'rose')]);

      expect(primaryShown()).toBe(primaryOf(themes[2]));
      expect(document.documentElement.style.colorScheme).toBe(scheme);
      expect(localStorage.getItem(colourThemeKey)).withContext('the pick is the profile\'s, not the browser\'s').toBeNull();
      await openMenu(app);
      expect(menuItems().map(item => item.textContent?.trim())).toEqual(['Azure', 'Green', '✓ Rose']);
    });

    it('UI-7: picking the theme already shown sends nothing, so a profile without one keeps following the default', async () => {
      const app = await openApp();
      app.answerThemes(withDefault('green'));
      app.answerProfiles([profile('a', 'Home', true)]);

      await openMenu(app);
      menuItems()[1].click();
      await tick(app);

      expect(app.http.match(request => request.method === 'PUT').length).toBe(0);
    });

    it('UI-7 example 6: a refused pick reads the profiles again and shows the API\'s theme', async () => {
      spyOn(console, 'error');
      const app = await openApp();
      app.answerThemes(withDefault('green'));
      app.answerProfiles([profile('a', 'Home', true)]);

      await openMenu(app);
      menuItems()[2].click();
      await tick(app);
      app.http.expectOne(request => request.method === 'PUT').flush({}, { status: 409, statusText: 'Conflict' });
      app.fixture.detectChanges();
      app.answerProfiles([profile('a', 'Home', true)]);

      expect(primaryShown()).toBe(primaryOf(themes[1]));
    });

    it('UI-7 example 7: switching profile shows the new profile\'s theme without a reload', async () => {
      const app = await openApp();
      app.answerThemes(withDefault('azure'));
      app.answerProfiles([profile('a', 'Home', true, 'rose'), profile('b', 'Kids', false, 'green')]);
      expect(primaryShown()).toBe(primaryOf(themes[2]));

      app.profile()!.click();
      await tick(app);
      Array.from(document.querySelectorAll<HTMLElement>('.profile-menu [mat-menu-item]')).find(item => item.textContent?.includes('Kids'))!.click();
      await tick(app);
      app.http.expectOne(request => request.method === 'PUT' && request.url.endsWith('/Profiles/current'))
        .flush(null, { status: 204, statusText: 'No Content' });
      app.fixture.detectChanges();
      app.answerProfiles([profile('a', 'Home', false, 'rose'), profile('b', 'Kids', true, 'green')]);

      expect(primaryShown()).toBe(primaryOf(themes[1]));
      expect(loads).withContext('no page reload').toEqual([]);
    });

    it('shows no theme menu when the themes cannot be read, and keeps the colours shown', async () => {
      const app = await openApp();

      app.answerThemes({}, 500);

      expect(app.shell.querySelector('.top-bar .colour-theme-button')).toBeNull();
      expect(app.shell.querySelector('.top-bar .theme-switch')).not.toBeNull();
    });

    it('asks nothing on the sign-in page', async () => {
      await openApp('/sign-in');

      expect(TestBed.inject(HttpTestingController).match(request => request.url.endsWith('/Themes')).length).toBe(0);
    });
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

    expect(profileMenuItems().map(item => item.textContent?.trim())).toEqual(['✓ Default', 'Kids', 'Manage profiles']);
  });

  describe('switching profile (USER-5)', () => {
    const three = [
      { id: 'a', name: 'Default', current: true },
      { id: 'b', name: 'Kids', current: false },
      { id: 'c', name: 'Music', current: false },
    ];
    const marked = (current: string) => three.map(profile => ({ ...profile, current: profile.id === current }));
    const switches = (app: Awaited<ReturnType<typeof openApp>>) =>
      app.http.match(request => request.method === 'PUT' && request.url.endsWith('/Profiles/current'));
    const pick = async (app: Awaited<ReturnType<typeof openApp>>, name: string) => {
      profileMenuItems().find(item => item.textContent?.includes(name))!.click();
      await app.fixture.whenStable();
      app.fixture.detectChanges();
    };

    it('lists every profile with the current one ticked, and switches to the one picked (R49)', async () => {
      const app = await openApp();
      app.answerProfiles(three);
      await openProfileMenu(app);
      expect(profileMenuItems().map(item => item.textContent?.trim())).toEqual(['✓ Default', 'Kids', 'Music', 'Manage profiles']);

      await pick(app, 'Kids');
      const put = app.http.expectOne(request => request.method === 'PUT' && request.url.endsWith('/Profiles/current'));
      expect(put.request.body).toEqual({ id: 'b' });
      put.flush(null, { status: 204, statusText: 'No Content' });
      app.fixture.detectChanges();
      app.answerProfiles(marked('b'));

      expect(app.profile()?.textContent?.trim()).toBe('Kids');
      expect(profileMenuItems().length).toBe(0);
      await openProfileMenu(app);
      expect(profileMenuItems().map(item => item.textContent?.trim())).toEqual(['Default', '✓ Kids', 'Music', 'Manage profiles']);
    });

    it('sends nothing when the current profile is picked again', async () => {
      const app = await openApp();
      app.answerProfiles(three);
      await openProfileMenu(app);

      await pick(app, 'Default');

      expect(switches(app).length).toBe(0);
      expect(app.profile()?.textContent?.trim()).toBe('Default');
    });

    for (const [status, why] of [[404, 'the profile was deleted in another tab'], [500, 'the API failed']] as const) {
      it(`reads the list again when a switch fails because ${why} (R49)`, async () => {
        spyOn(console, 'error');
        const app = await openApp();
        app.answerProfiles(three);
        await openProfileMenu(app);

        await pick(app, 'Music');
        app.http.expectOne(request => request.method === 'PUT').flush({}, { status, statusText: String(status) });
        app.fixture.detectChanges();
        app.answerProfiles([three[0], three[1]]);

        expect(profileMenuItems().length).toBe(0);
        expect(app.profile()?.textContent?.trim()).toBe('Default');
        await openProfileMenu(app);
        expect(profileMenuItems().map(item => item.textContent?.trim())).toEqual(['✓ Default', 'Kids', 'Manage profiles']);
      });
    }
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
    expect(app.shell.querySelectorAll('.top-bar nav a').length).withContext('the pages and Themes (an admin)').toBe(pages.length + 1);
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

  describe('clearing the download queue (FILE-8, R98)', () => {
    type App = Awaited<ReturnType<typeof openApp>>;
    const job = (id: string, state: DownloadJob['state']): DownloadJob => ({
      id, videoId: id, videoFormatId: '18', audioFormatId: null, state,
      file: 0, percent: null, size: null, speed: null, eta: null, error: null,
    });
    const running = job('a', 'running');
    const waiting = (count: number) => ['b', 'c', 'd'].slice(0, count).map(id => job(id, 'queued'));
    const answerDownloads = (app: App, jobs: DownloadJob[]) => {
      app.http.expectOne(request => request.method === 'GET' && request.url.endsWith('/Downloads')).flush(jobs);
      app.fixture.detectChanges();
    };
    const clearQueue = (app: App) => app.shell.querySelector<HTMLButtonElement>('.top-bar button.clear-queue');
    const dialog = () => document.querySelector<HTMLElement>('mat-dialog-container');
    const settle = async (app: App) => {
      await app.fixture.whenStable();
      app.fixture.detectChanges();
    };
    const clears = (app: App) => app.http.match(request => request.method === 'DELETE' && request.url.endsWith('/Downloads/queued'));
    /** An admin's top bar with the disk space and the jobs answered. */
    const openAsAdmin = async (jobs: DownloadJob[]) => {
      const app = await openApp();
      app.answerMe(owner);
      app.answer({ totalBytes: total, freeBytes: free });
      answerDownloads(app, jobs);
      return app;
    };
    const press = async (app: App, label: string) => {
      Array.from(dialog()!.querySelectorAll('button')).find(button => button.textContent!.trim() === label)!.click();
      await settle(app);
    };

    afterEach(() => TestBed.inject(MatDialog).closeAll());

    it('clear queue button: next to the disk space for an admin, enabled while downloads wait, read again with the disk space', async () => {
      const app = await openAsAdmin([running, ...waiting(2)]);

      expect(clearQueue(app)?.textContent?.trim()).toBe('Clear queue');
      expect(app.space()?.nextElementSibling).toBe(clearQueue(app));
      expect(clearQueue(app)!.disabled).toBeFalse();

      TestBed.inject(DiskSpaceRefresh).request();
      app.answer({ totalBytes: total, freeBytes: free });
      answerDownloads(app, [running]);

      expect(clearQueue(app)!.disabled).toBeTrue();
    });

    it('clear queue button: none for a member, and api/Downloads not read for it', async () => {
      const app = await openApp();

      app.answerMe({ id: 'b', name: 'Bob', admin: false, mode: 'local' });
      app.answer({ totalBytes: total, freeBytes: free });

      expect(clearQueue(app)).toBeNull();
      expect(app.http.match(request => request.url.endsWith('/Downloads')).length).toBe(0);
    });

    for (const [count, question] of [
      [2, 'Drop 2 waiting downloads? The one downloading now finishes.'],
      [1, 'Drop 1 waiting download? The one downloading now finishes.'],
    ] as const) {
      it(`clear queue asks first: "${question}", then Drop clears the queue and reads the count again`, async () => {
        const app = await openAsAdmin([running, ...waiting(3)]);

        clearQueue(app)!.click();
        answerDownloads(app, [running, ...waiting(count)]);
        await settle(app);

        expect(dialog()?.textContent).toContain(question);
        expect(clears(app).length).withContext('not before Drop').toBe(0);

        await press(app, 'Drop');
        const clear = clears(app);
        expect(clear.length).toBe(1);
        clear[0].flush({ dropped: count });
        app.fixture.detectChanges();
        answerDownloads(app, [running]);

        expect(dialog()).toBeNull();
        expect(clearQueue(app)!.disabled).toBeTrue();
      });
    }

    it('clear queue asks first: Cancel sends nothing', async () => {
      const app = await openAsAdmin([running, ...waiting(2)]);
      clearQueue(app)!.click();
      answerDownloads(app, [running, ...waiting(2)]);
      await settle(app);

      await press(app, 'Cancel');

      expect(dialog()).toBeNull();
      expect(clears(app).length).toBe(0);
      expect(clearQueue(app)!.disabled).toBeFalse();
    });

    it('clear queue asks first: no dialog once nothing waits any more, and the button turns disabled', async () => {
      const app = await openAsAdmin([running, ...waiting(2)]);

      clearQueue(app)!.click();
      answerDownloads(app, [running]);
      await settle(app);

      expect(dialog()).toBeNull();
      expect(clears(app).length).toBe(0);
      expect(clearQueue(app)!.disabled).toBeTrue();
    });

    it('clear queue on a phone: in the page menu instead of the top bar, asking first as on a wide screen', async () => {
      screen.set('phone');
      const app = await openAsAdmin([running, ...waiting(2)]);
      const menuItem = () => document.querySelector<HTMLButtonElement>('.page-menu button.clear-queue');

      expect(clearQueue(app)).withContext('no top-bar button on a phone').toBeNull();

      app.shell.querySelector<HTMLButtonElement>('.top-bar .menu-button')!.click();
      await settle(app);

      expect(menuItem()?.textContent?.trim()).toBe('Clear queue');
      expect(menuItem()!.disabled).toBeFalse();

      menuItem()!.click();
      answerDownloads(app, [running, ...waiting(2)]);
      await settle(app);

      expect(dialog()?.textContent).toContain('Drop 2 waiting downloads? The one downloading now finishes.');
    });
  });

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
