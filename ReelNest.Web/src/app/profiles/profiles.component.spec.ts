import { Component } from '@angular/core';
import { PortalModule } from '@angular/cdk/portal';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideNoopAnimations } from '@angular/platform-browser/animations';

import { AppModule } from '../app.module';
import { BottomBar } from '../bottom-bar';
import { ColourTheme, Profile } from '../service/reelnest-api.service';
import { ColourThemes } from '../themes/colour-themes';
import { applyColours, shownColoursKey } from '../theme';
import { ProfileList } from './profile-list';
import { ProfilesComponent } from './profiles.component';

/** The bottom bar, as `AppComponent` shows it. */
@Component({
  template: `<footer><ng-template [cdkPortalOutlet]="bottomBar.content()" /></footer>`,
  standalone: false
})
class BottomBarHostComponent {
  constructor(readonly bottomBar: BottomBar) {}
}

const defaultProfile: Profile = { id: 'a', name: 'Default', current: true };
const kids: Profile = { id: 'b', name: 'Kids', current: false };

describe('ProfilesComponent', () => {
  let fixture: ComponentFixture<ProfilesComponent>;
  let bar: ComponentFixture<BottomBarHostComponent>;
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppModule, PortalModule],
      declarations: [BottomBarHostComponent],
      providers: [provideNoopAnimations(), provideHttpClientTesting()],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
    http.expectOne('config.json').flush({});
    bar = TestBed.createComponent(BottomBarHostComponent);
  });

  afterEach(() => TestBed.inject(MatDialog).closeAll());

  const settle = async () => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    bar.detectChanges();
  };
  const page = () => fixture.nativeElement as HTMLElement;
  const footer = () => bar.nativeElement as HTMLElement;
  const status = () => footer().querySelector('.status')?.textContent?.trim();
  const rows = () => Array.from(page().querySelectorAll<HTMLElement>('.profile'));
  const names = () => rows().map(row => row.querySelector('.name')?.textContent?.trim());
  const marked = () => rows().filter(row => row.querySelector('.current-mark')).map(row => row.querySelector('.name')?.textContent?.trim());
  const deleteButton = (row: number) => rows()[row].querySelector<HTMLButtonElement>('button.delete')!;

  const type = async (input: HTMLInputElement, text: string) => {
    input.value = text;
    input.dispatchEvent(new Event('input'));
    await settle();
  };
  /** What pressing Enter in the field does. */
  const submit = async (form: HTMLFormElement) => {
    form.dispatchEvent(new Event('submit'));
    await settle();
  };
  const newName = () => page().querySelector<HTMLInputElement>('input.new-name')!;
  const addButton = () => page().querySelector<HTMLButtonElement>('button.add')!;
  const addForm = () => newName().closest('form')!;

  /** Answers the list read, as the API would. */
  const answerList = async (body: object, status = 200) => {
    http.expectOne(request => request.method === 'GET' && request.url.endsWith('/Profiles'))
      .flush(body, { status, statusText: String(status) });
    await settle();
  };

  /** Opens the page and answers its reads: the profiles, then the themes (UI-7). */
  async function openPage(profiles: object = [defaultProfile, kids], status = 200, themes: ColourTheme[] = []) {
    fixture = TestBed.createComponent(ProfilesComponent);
    await settle();
    await answerList(profiles, status);
    http.expectOne(request => request.url.endsWith('/Themes')).flush(themes);
    await settle();
  }

  describe('the list', () => {
    it('lists the profiles in the order the API gives, the current one marked, and counts them', async () => {
      await openPage();

      expect(names()).toEqual(['Default', 'Kids']);
      expect(marked()).toEqual(['Default']);
      expect(rows()[0].querySelector('.current-mark')?.textContent?.trim()).toBe('Current');
      expect(status()).toBe('2 profiles');
      expect(deleteButton(0).disabled).toBeFalse();
      expect(deleteButton(1).disabled).toBeFalse();
    });

    it('offers no Delete on the only profile (R45, R48)', async () => {
      await openPage([defaultProfile]);

      expect(status()).toBe('1 profile');
      expect(deleteButton(0).disabled).toBeTrue();
      expect(deleteButton(0).closest('[title]')?.getAttribute('title')).toBe('The last profile cannot be deleted');
    });

    it('shows why the list failed and reads it again on Retry', async () => {
      await openPage({ detail: 'The database is locked' }, 500);

      expect(page().querySelector('.error')?.textContent).toContain('The database is locked');
      expect(status()).toBe('Could not load the profiles.');

      footer().querySelector<HTMLButtonElement>('button.retry')!.click();
      await settle();
      await answerList([defaultProfile]);

      expect(names()).toEqual(['Default']);
      expect(page().querySelector('.error')).toBeNull();
      expect(footer().querySelector('button.retry')).toBeNull();
    });

    it('shares the list with the top bar', async () => {
      await openPage();

      expect(TestBed.inject(ProfileList).current()?.name).toBe('Default');
    });
  });
  describe('adding', () => {
    beforeEach(async () => await openPage([defaultProfile]));

    it('adds a profile, then reads the list again and empties the field (R49)', async () => {
      expect(addButton().disabled).toBeTrue();
      await type(newName(), '   ');
      expect(addButton().disabled).toBeTrue();

      await type(newName(), ' Music ');
      expect(addButton().disabled).toBeFalse();
      await submit(addForm());

      const post = http.expectOne(request => request.method === 'POST' && request.url.endsWith('/Profiles'));
      expect(post.request.body).toEqual({ name: 'Music' });
      post.flush({ id: 'c', name: 'Music', current: false }, { status: 201, statusText: 'Created' });
      await settle();
      await answerList([defaultProfile, { id: 'c', name: 'Music', current: false }]);

      expect(names()).toEqual(['Default', 'Music']);
      expect(newName().value).toBe('');
      expect(status()).toBe('2 profiles');
    });

    it('keeps text typed while the add was in flight', async () => {
      await type(newName(), 'Music');
      await submit(addForm());
      await type(newName(), 'Podcasts');

      http.expectOne(request => request.method === 'POST')
        .flush({ id: 'c', name: 'Music', current: false }, { status: 201, statusText: 'Created' });
      await settle();
      await answerList([defaultProfile, { id: 'c', name: 'Music', current: false }]);

      expect(newName().value).toBe('Podcasts');
    });

    it('shows why a name was refused and keeps the text', async () => {
      await type(newName(), 'default');
      await submit(addForm());

      expect(addButton().disabled).toBeTrue();
      http.expectOne(request => request.method === 'POST')
        .flush({ detail: 'There is already a profile named Default' }, { status: 400, statusText: 'Bad Request' });
      await settle();
      await answerList([defaultProfile]);

      expect(page().querySelector('.add-error')?.textContent).toContain('There is already a profile named Default');
      expect(newName().value).toBe('default');
      expect(addButton().disabled).toBeFalse();
    });

    it('sends nothing for a blank name on Enter', async () => {
      await type(newName(), '  ');
      await submit(addForm());

      http.verify();
    });
  });
  describe('renaming', () => {
    beforeEach(async () => await openPage());

    const renameButton = (row: number) => rows()[row].querySelector<HTMLButtonElement>('button.rename')!;
    const renameField = (row: number) => rows()[row].querySelector<HTMLInputElement>('input.rename-name');
    const startRename = async (row: number) => {
      renameButton(row).click();
      await settle();
    };

    it('renames in the row, reads the list again, and the top bar follows (R49)', async () => {
      await startRename(0);
      expect(renameField(0)?.value).toBe('Default');
      expect(document.activeElement).toBe(renameField(0));

      await type(renameField(0)!, 'Main');
      await submit(renameField(0)!.closest('form')!);

      const put = http.expectOne(request => request.method === 'PUT' && request.url.endsWith('/Profiles/a'));
      expect(put.request.body).toEqual({ name: 'Main' });
      put.flush({ id: 'a', name: 'Main', current: true });
      await settle();
      await answerList([{ ...defaultProfile, name: 'Main' }, kids]);

      expect(names()).toEqual(['Main', 'Kids']);
      expect(renameField(0)).toBeNull();
      expect(TestBed.inject(ProfileList).current()?.name).toBe('Main');
    });

    it('keeps the field of another row open when an earlier save finishes meanwhile', async () => {
      await startRename(1);
      await type(renameField(1)!, 'Children');
      await submit(renameField(1)!.closest('form')!);
      await startRename(0);
      await type(renameField(0)!, 'Main');

      http.expectOne(request => request.method === 'PUT' && request.url.endsWith('/Profiles/b'))
        .flush({ id: 'b', name: 'Children', current: false });
      await settle();
      await answerList([defaultProfile, { ...kids, name: 'Children' }]);

      expect(renameField(1)).toBeNull();
      expect(renameField(0)?.value).toBe('Main');
    });

    it('cancels a rename on Escape and on Cancel, sending nothing', async () => {
      await startRename(1);
      await type(renameField(1)!, 'Children');
      renameField(1)!.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
      await settle();

      expect(renameField(1)).toBeNull();
      expect(names()).toEqual(['Default', 'Kids']);

      await startRename(1);
      expect(renameField(1)?.value).toBe('Kids');
      rows()[1].querySelector<HTMLButtonElement>('button.cancel')!.click();
      await settle();

      expect(renameField(1)).toBeNull();
      http.verify();
    });

    it('shows why a rename was refused in that row and keeps the field open', async () => {
      await startRename(1);
      await type(renameField(1)!, 'default');
      await submit(renameField(1)!.closest('form')!);

      http.expectOne(request => request.method === 'PUT' && request.url.endsWith('/Profiles/b'))
        .flush({ detail: 'There is already a profile named Default' }, { status: 400, statusText: 'Bad Request' });
      await settle();
      await answerList([defaultProfile, kids]);

      expect(rows()[1].querySelector('.rename-error')?.textContent).toContain('There is already a profile named Default');
      expect(renameField(1)?.value).toBe('default');
    });
  });
  describe('deleting', () => {
    beforeEach(async () => await openPage());

    const dialog = () => document.querySelector<HTMLElement>('mat-dialog-container');
    const askToDelete = async (row: number) => {
      deleteButton(row).click();
      await settle();
    };
    const press = async (label: string) => {
      Array.from(dialog()!.querySelectorAll('button')).find(button => button.textContent!.trim() === label)!.click();
      await settle();
    };
    const expectDelete = (id: string) =>
      http.expectOne(request => request.method === 'DELETE' && request.url.endsWith(`/Profiles/${id}`));
    const actionError = () => page().querySelector('.action-error')?.textContent?.trim();

    it('asks first, naming the profile, and sends nothing on Cancel or a click outside (R48)', async () => {
      await askToDelete(0);
      expect(dialog()?.textContent).toContain('Default');

      await press('Cancel');
      expect(dialog()).toBeNull();

      await askToDelete(0);
      document.querySelector<HTMLElement>('.cdk-overlay-backdrop')!.click();
      await settle();

      expect(dialog()).toBeNull();
      http.verify();
      expect(names()).toEqual(['Default', 'Kids']);
    });

    it('deletes on confirm, reads the list again, and the current profile moves to the next oldest (R47, R49)', async () => {
      await askToDelete(0);
      await press('Delete');

      expectDelete('a').flush(null, { status: 204, statusText: 'No Content' });
      await settle();
      await answerList([{ ...kids, current: true }]);

      expect(names()).toEqual(['Kids']);
      expect(marked()).toEqual(['Kids']);
      expect(TestBed.inject(ProfileList).current()?.name).toBe('Kids');
      expect(deleteButton(0).disabled).toBeTrue();
    });

    it('says a profile deleted elsewhere no longer exists and reads the list again (R49)', async () => {
      await askToDelete(1);
      await press('Delete');

      expectDelete('b').flush(null, { status: 404, statusText: 'Not Found' });
      await settle();
      await answerList([defaultProfile]);

      expect(actionError()).toBe('This profile no longer exists.');
      expect(names()).toEqual(['Default']);
    });

    it('shows why the last profile was kept when another tab deleted the other one (R45)', async () => {
      await askToDelete(1);
      await press('Delete');

      expectDelete('b').flush({ detail: 'The last profile cannot be deleted' }, { status: 409, statusText: 'Conflict' });
      await settle();
      await answerList([{ ...kids, current: true }]);

      expect(actionError()).toBe('The last profile cannot be deleted');
      expect(names()).toEqual(['Kids']);
    });

    it('says a profile renamed after it was deleted elsewhere no longer exists, and closes the field', async () => {
      rows()[1].querySelector<HTMLButtonElement>('button.rename')!.click();
      await settle();
      await type(rows()[1].querySelector<HTMLInputElement>('input.rename-name')!, 'Children');
      await submit(rows()[1].querySelector('form')!);

      http.expectOne(request => request.method === 'PUT').flush(null, { status: 404, statusText: 'Not Found' });
      await settle();
      await answerList([defaultProfile]);

      expect(actionError()).toBe('This profile no longer exists.');
      expect(page().querySelector('input.rename-name')).toBeNull();
      expect(names()).toEqual(['Default']);
    });
  });
  describe('the theme of each profile (UI-7)', () => {
    const theme = (id: string, name: string, more: Partial<ColourTheme> = {}): ColourTheme =>
      ({ id, name, primary: '#00ff00', tertiary: '#ff0000', builtIn: true, enabled: true, default: false, ...more });
    const themes = [
      theme('azure', 'Azure', { default: true }),
      theme('green', 'Green'),
      theme('rose', 'Rose'),
      theme('violet', 'Violet', { enabled: false }),
    ];
    const home: Profile = { id: 'a', name: 'Home', current: true, themeId: 'rose' };
    const kidsNone: Profile = { id: 'b', name: 'Kids', current: false, themeId: null };
    const choice = (row: number) => rows()[row].querySelector<HTMLSelectElement>('select.theme-choice')!;
    const options = (row: number) => Array.from(choice(row).options).map(option => option.textContent?.trim());
    const chosen = (row: number) => choice(row).selectedOptions[0]?.textContent?.trim();
    const choose = async (row: number, label: string) => {
      const select = choice(row);
      select.value = Array.from(select.options).find(option => option.textContent?.trim() === label)!.value;
      select.dispatchEvent(new Event('change'));
      await settle();
    };
    const expectThemePut = (id: string) =>
      http.expectOne(request => request.method === 'PUT' && request.url.endsWith(`/Profiles/${id}/theme`));

    const openWithThemes = (profiles: Profile[]) => openPage(profiles, 200, themes);

    afterEach(() => {
      localStorage.removeItem(shownColoursKey);
      applyColours(null, document.documentElement.style);
    });

    it('example 9: offers Default and the enabled themes on every row, each on its profile\'s theme', async () => {
      await openWithThemes([home, kidsNone]);

      expect(options(0)).toEqual(['Default', 'Azure', 'Green', 'Rose']);
      expect(options(1)).toEqual(['Default', 'Azure', 'Green', 'Rose']);
      expect(chosen(0)).toBe('Rose');
      expect(chosen(1)).toBe('Default');
    });

    it('example 9: a profile naming a disabled theme shows Default', async () => {
      await openWithThemes([{ ...home, themeId: 'violet' }]);

      expect(chosen(0)).toBe('Default');
    });

    it('example 10: choosing a theme for another profile sets it and reads the list again; the shown theme stays', async () => {
      await openWithThemes([home, kidsNone]);
      const colourThemes = TestBed.inject(ColourThemes);
      expect(colourThemes.shown()).toBe('rose');

      await choose(1, 'Green');
      const put = expectThemePut('b');
      expect(put.request.body).toEqual({ themeId: 'green' });
      put.flush({ ...kidsNone, themeId: 'green' });
      await settle();
      await answerList([home, { ...kidsNone, themeId: 'green' }]);

      expect(chosen(1)).toBe('Green');
      expect(colourThemes.shown()).toBe('rose');
    });

    it('a refused change shows the reason and puts the choice back on the stored theme', async () => {
      await openWithThemes([home, kidsNone]);

      await choose(0, 'Green');
      expectThemePut('a').flush({ detail: 'The theme Green is disabled' }, { status: 409, statusText: 'Conflict' });
      await settle();
      await answerList([home, kidsNone]);

      expect(page().querySelector('.action-error')?.textContent?.trim()).toBe('The theme Green is disabled');
      expect(chosen(0)).toBe('Rose');
    });

    it('offers no theme choice while the themes cannot be read', async () => {
      spyOn(console, 'error');
      fixture = TestBed.createComponent(ProfilesComponent);
      await settle();
      await answerList([home, kidsNone]);
      http.expectOne(request => request.url.endsWith('/Themes')).flush({}, { status: 500, statusText: 'Error' });
      await settle();

      expect(page().querySelector('select.theme-choice')).toBeNull();
      expect(names()).toEqual(['Home', 'Kids']);
    });

    it('example 10: Default on the current profile clears its theme, and the default theme shows', async () => {
      await openWithThemes([home, kidsNone]);

      await choose(0, 'Default');
      const put = expectThemePut('a');
      expect(put.request.body).toEqual({ themeId: null });
      put.flush({ ...home, themeId: null });
      await settle();
      await answerList([{ ...home, themeId: null }, kidsNone]);

      expect(chosen(0)).toBe('Default');
      expect(TestBed.inject(ColourThemes).shown()).toBe('azure');
    });
  });

  describe('the download defaults of each profile (USER-6)', () => {
    const home: Profile = { id: 'a', name: 'Home', current: true, defaults: { downloadKind: 'merge', maxHeight: 720, container: 'mp4' } };
    const kidsNone: Profile = { id: 'b', name: 'Kids', current: false };
    const select = (row: number, name: string) => rows()[row].querySelector<HTMLSelectElement>(`select.${name}`)!;
    const chosen = (row: number) => ['kind-choice', 'height-choice', 'container-choice']
      .map(name => select(row, name).selectedOptions[0]?.textContent?.trim());
    const choose = async (row: number, name: string, label: string) => {
      const choice = select(row, name);
      choice.value = Array.from(choice.options).find(option => option.textContent?.trim() === label)!.value;
      choice.dispatchEvent(new Event('change'));
      await settle();
    };
    const expectDefaultsPut = (id: string) =>
      http.expectOne(request => request.method === 'PUT' && request.url.endsWith(`/Profiles/${id}/defaults`));

    it('example 11: shows each profile\'s defaults, unset ones as "any"', async () => {
      await openPage([home, kidsNone]);

      expect(chosen(0)).toEqual(['Video + audio', '720p', 'MP4']);
      expect(chosen(1)).toEqual(['No preselection', 'Any height', 'Any container']);
      expect(Array.from(select(0, 'height-choice').options).map(option => option.textContent?.trim()))
        .toEqual(['Any height', '144p', '240p', '360p', '480p', '720p', '1080p', '1440p', '2160p']);
    });

    it('example 11: a change sends all three defaults and reads the list again', async () => {
      await openPage([home, kidsNone]);

      await choose(1, 'kind-choice', 'Audio only');
      const put = expectDefaultsPut('b');
      expect(put.request.body).toEqual({ downloadKind: 'audio', maxHeight: null, container: null });
      const saved = { ...kidsNone, defaults: { downloadKind: 'audio', maxHeight: null, container: null } };
      put.flush(saved);
      await settle();
      await answerList([home, saved]);

      expect(chosen(1)).toEqual(['Audio only', 'Any height', 'Any container']);

      await choose(0, 'height-choice', '1080p');
      expect(expectDefaultsPut('a').request.body).toEqual({ downloadKind: 'merge', maxHeight: 1080, container: 'mp4' });
    });

    it('example 11: a refused change shows the reason and puts the stored defaults back', async () => {
      await openPage([home, kidsNone]);

      await choose(0, 'container-choice', 'WebM');
      expectDefaultsPut('a').flush({ detail: 'The container is mp4 or webm' }, { status: 400, statusText: 'Bad Request' });
      await settle();
      await answerList([home, kidsNone]);

      expect(page().querySelector('.action-error')?.textContent?.trim()).toBe('The container is mp4 or webm');
      expect(chosen(0)).toEqual(['Video + audio', '720p', 'MP4']);
    });
  });

  describe('the search defaults of each profile (USER-10)', () => {
    const chosenDefaults = { uploaded: 'week', length: 'long', features: ['hd'], order: 'views', sort: 'date', sortDirection: 'desc' };
    const noDefaults = { uploaded: null, length: null, features: [], order: null, sort: null, sortDirection: null };
    const home: Profile = { id: 'a', name: 'Home', current: true, searchDefaults: chosenDefaults as Profile['searchDefaults'] };
    const kidsNone: Profile = { id: 'b', name: 'Kids', current: false };
    const part = (row: number) => rows()[row].querySelector<HTMLElement>('.search-defaults')!;
    const select = (row: number, name: string) => part(row).querySelector<HTMLSelectElement>(`select.${name}`)!;
    const chosen = (row: number) => ['uploaded-choice', 'length-choice', 'order-choice', 'sort-choice']
      .map(name => select(row, name).selectedOptions[0]?.textContent?.trim());
    const ticked = (row: number) => Array.from(part(row).querySelectorAll<HTMLInputElement>('input.feature-choice'))
      .filter(box => box.checked).map(box => box.value);
    const choose = async (row: number, name: string, label: string) => {
      const choice = select(row, name);
      choice.value = Array.from(choice.options).find(option => option.textContent?.trim() === label)!.value;
      choice.dispatchEvent(new Event('change'));
      await settle();
    };
    const tick = async (row: number, feature: string) => {
      const box = part(row).querySelector<HTMLInputElement>(`input.feature-choice[value="${feature}"]`)!;
      box.checked = !box.checked;
      box.dispatchEvent(new Event('change'));
      await settle();
    };
    const expectSearchDefaultsPut = (id: string) =>
      http.expectOne(request => request.method === 'PUT' && request.url.endsWith(`/Profiles/${id}/search-defaults`));

    it('example 10: shows each profile\'s search defaults, unset ones as "any"', async () => {
      await openPage([home, kidsNone]);

      expect(chosen(0)).toEqual(['this week', 'long (over 20 min)', 'most viewed (rough)', 'Newest first']);
      expect(ticked(0)).toEqual(['hd']);
      expect(chosen(1)).toEqual(['any time', 'any', 'relevance', 'Relevance']);
      expect(ticked(1)).toEqual([]);
    });

    it('example 10: a sort stored without a direction shows its first direction', async () => {
      await openPage([{ ...kidsNone, current: true, searchDefaults: { ...noDefaults, sort: 'views' } as Profile['searchDefaults'] }]);

      expect(chosen(0)[3]).toBe('Most viewed first');
    });

    it('example 10: a change sends all search defaults and reads the list again', async () => {
      await openPage([home, kidsNone]);

      await choose(1, 'sort-choice', 'Title A-Z');
      const put = expectSearchDefaultsPut('b');
      expect(put.request.body).toEqual({ ...noDefaults, sort: 'title', sortDirection: 'asc' });
      const saved = { ...kidsNone, searchDefaults: { ...noDefaults, sort: 'title', sortDirection: 'asc' } } as Profile;
      put.flush(saved);
      await settle();
      await answerList([home, saved]);

      expect(chosen(1)).toEqual(['any time', 'any', 'relevance', 'Title A-Z']);

      await tick(0, 'subtitles');
      expect(expectSearchDefaultsPut('a').request.body).toEqual({ ...chosenDefaults, features: ['hd', 'subtitles'] });
    });

    it('example 10: a refused change shows the reason and puts the stored search defaults back', async () => {
      await openPage([home, kidsNone]);

      await tick(0, 'live');
      const put = expectSearchDefaultsPut('a');
      expect(put.request.body.features).toEqual(['live', 'hd']);
      put.flush({ detail: 'Live cannot be combined with a length.' }, { status: 400, statusText: 'Bad Request' });
      await settle();
      await answerList([home, kidsNone]);

      expect(page().querySelector('.action-error')?.textContent?.trim()).toBe('Live cannot be combined with a length.');
      expect(ticked(0)).toEqual(['hd']);
      expect(chosen(0)).toEqual(['this week', 'long (over 20 min)', 'most viewed (rough)', 'Newest first']);
    });
  });
});
