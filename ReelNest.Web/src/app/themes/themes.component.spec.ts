import { Component } from '@angular/core';
import { PortalModule } from '@angular/cdk/portal';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideNoopAnimations } from '@angular/platform-browser/animations';

import { AppModule } from '../app.module';
import { BottomBar } from '../bottom-bar';
import { ColourTheme } from '../service/reelnest-api.service';
import { applyColours, colourThemeKey, shownColoursKey } from '../theme';
import { ThemesComponent } from './themes.component';

/** The bottom bar, as `AppComponent` shows it. */
@Component({
  template: `<footer><ng-template [cdkPortalOutlet]="bottomBar.content()" /></footer>`,
  standalone: false
})
class BottomBarHostComponent {
  constructor(readonly bottomBar: BottomBar) {}
}

const theme = (id: string, name: string, more: Partial<ColourTheme> = {}): ColourTheme =>
  ({ id, name, primary: '#0080ff', tertiary: '#0000ff', builtIn: true, enabled: true, default: false, ...more });
const azure = theme('azure', 'Azure', { default: true });
const green = theme('green', 'Green');
const violet = theme('violet', 'Violet', { enabled: false });
const forest = theme('f-1', 'Forest', { builtIn: false, primary: '#2e7d32', tertiary: '#8d6e63' });

describe('ThemesComponent', () => {
  let fixture: ComponentFixture<ThemesComponent>;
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

  afterEach(() => {
    TestBed.inject(MatDialog).closeAll();
    localStorage.removeItem(colourThemeKey);
    localStorage.removeItem(shownColoursKey);
    applyColours(null, document.documentElement.style);
  });

  const settle = async () => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    bar.detectChanges();
  };
  const page = () => fixture.nativeElement as HTMLElement;
  const status = () => (bar.nativeElement as HTMLElement).querySelector('.status')?.textContent?.trim();
  const rows = () => Array.from(page().querySelectorAll<HTMLElement>('.theme'));
  const row = (name: string) => rows().find(r => r.querySelector('.name')?.textContent?.trim() === name)!;
  const marks = (r: HTMLElement) => Array.from(r.querySelectorAll('.mark'), m => m.textContent?.trim());
  const buttons = (r: HTMLElement) => Array.from(r.querySelectorAll<HTMLButtonElement>('.actions button'), b => b.textContent?.trim());
  const button = (r: HTMLElement, label: string) =>
    Array.from(r.querySelectorAll<HTMLButtonElement>('button')).find(b => b.textContent?.trim() === label)!;
  const dialogButton = (label: string) =>
    Array.from(document.querySelectorAll<HTMLButtonElement>('mat-dialog-container button')).find(b => b.textContent?.trim() === label)!;

  const answerList = async (body: object, status = 200) => {
    http.expectOne(request => request.method === 'GET' && request.url.endsWith('/Themes'))
      .flush(body, { status, statusText: String(status) });
    await settle();
  };

  async function openPage(themes: object = [azure, green, violet, forest], status = 200) {
    fixture = TestBed.createComponent(ThemesComponent);
    await settle();
    await answerList(themes, status);
  }

  const type = async (selector: string, value: string) => {
    const field = page().querySelector<HTMLInputElement>(selector)!;
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await settle();
  };

  it('example 12: lists the themes with their marks; the default offers no Disable or Delete, built-ins no Delete', async () => {
    await openPage();

    expect(rows().map(r => r.querySelector('.name')?.textContent?.trim())).toEqual(['Azure', 'Green', 'Violet', 'Forest']);
    expect(marks(row('Azure'))).toEqual(['Default']);
    expect(buttons(row('Azure'))).toEqual([]);
    expect(buttons(row('Green'))).toEqual(['Disable', 'Make default']);
    expect(marks(row('Violet'))).toEqual(['Disabled']);
    expect(buttons(row('Violet'))).toEqual(['Enable']);
    expect(marks(row('Forest'))).toEqual(['Own']);
    expect(buttons(row('Forest'))).toEqual(['Disable', 'Make default', 'Delete']);
    expect(status()).toBe('4 themes');
  });

  it('example 12: Disable, Enable and Make default send the change, then read the list again', async () => {
    await openPage();

    for (const [name, label, method, url, body] of [
      ['Green', 'Disable', 'PUT', '/Themes/green/enabled', { enabled: false }],
      ['Violet', 'Enable', 'PUT', '/Themes/violet/enabled', { enabled: true }],
      ['Green', 'Make default', 'PUT', '/Themes/default', { id: 'green' }],
    ] as const) {
      button(row(name), label).click();
      const call = http.expectOne(request => request.method === method && request.url.endsWith(url));
      expect(call.request.body).withContext(label).toEqual(body);
      call.flush(null, { status: 204, statusText: 'No Content' });
      await answerList([azure, green, violet, forest]);
    }
  });

  it('example 12: adds an own theme from a name and two colour pickers, then reads the list again', async () => {
    await openPage();
    const add = () => page().querySelector<HTMLButtonElement>('button.add')!;
    expect(add().disabled).withContext('no name yet').toBeTrue();

    await type('input.new-name', '  Forest 2 ');
    await type('input.new-primary', '#112233');
    await type('input.new-tertiary', '#445566');
    expect(page().querySelector('input.new-primary')!.getAttribute('type')).toBe('color');
    add().click();
    await settle();

    const post = http.expectOne(request => request.method === 'POST' && request.url.endsWith('/Themes'));
    expect(post.request.body).toEqual({ name: 'Forest 2', primary: '#112233', tertiary: '#445566' });
    post.flush({ ...forest, id: 'f-2', name: 'Forest 2' }, { status: 201, statusText: 'Created' });
    await answerList([azure, green, violet, forest, { ...forest, id: 'f-2', name: 'Forest 2' }]);
    expect(page().querySelector<HTMLInputElement>('input.new-name')!.value).toBe('');
  });

  it("example 12: a refused theme shows the API's detail and keeps the name", async () => {
    await openPage();

    await type('input.new-name', 'Azure');
    page().querySelector<HTMLButtonElement>('button.add')!.click();
    await settle();
    http.expectOne(request => request.method === 'POST').flush({ detail: 'A theme with this name exists' }, { status: 409, statusText: 'Conflict' });
    await answerList([azure, green, violet, forest]);

    expect(page().querySelector('.add-error')?.textContent?.trim()).toBe('A theme with this name exists');
    expect(page().querySelector<HTMLInputElement>('input.new-name')!.value).toBe('Azure');
  });

  it('example 12: deletes an own theme only after confirming', async () => {
    await openPage();

    button(row('Forest'), 'Delete').click();
    await settle();
    dialogButton('Cancel').click();
    await settle();
    expect(http.match(request => request.method === 'DELETE').length).toBe(0);

    button(row('Forest'), 'Delete').click();
    await settle();
    dialogButton('Delete').click();
    await settle();
    http.expectOne(request => request.method === 'DELETE' && request.url.endsWith('/Themes/f-1'))
      .flush(null, { status: 204, statusText: 'No Content' });
    await answerList([azure, green, violet]);

    expect(rows().length).toBe(3);
  });

  it("example 12: a refused change shows the API's detail above the list", async () => {
    await openPage();

    button(row('Green'), 'Disable').click();
    http.expectOne(request => request.method === 'PUT').flush(
      { detail: 'The default theme stays enabled; make another theme the default first' }, { status: 409, statusText: 'Conflict' });
    await answerList([azure, green, violet, forest]);

    expect(page().querySelector('.action-error')?.textContent?.trim()).toBe('The default theme stays enabled; make another theme the default first');
  });

  it('says why the list could not be read, with Retry', async () => {
    await openPage({}, 500);

    expect(status()).toBe('Could not load the themes.');
    (bar.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('button.retry')!.click();
    await answerList([azure]);
    expect(status()).toBe('1 theme');
  });
});
