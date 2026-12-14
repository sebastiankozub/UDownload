import { Component } from '@angular/core';
import { PortalModule } from '@angular/cdk/portal';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideNoopAnimations } from '@angular/platform-browser/animations';

import { AppModule } from '../app.module';
import { BottomBar } from '../bottom-bar';
import { AppUser, Me } from '../service/reelnest-api.service';
import { UsersComponent } from './users.component';

/** The bottom bar, as `AppComponent` shows it. */
@Component({
  template: `<footer><ng-template [cdkPortalOutlet]="bottomBar.content()" /></footer>`,
  standalone: false
})
class BottomBarHostComponent {
  constructor(readonly bottomBar: BottomBar) {}
}

const ann: AppUser = { id: 'a', name: 'Ann', email: 'ann@example.com', role: 'admin', enabled: true, owner: true, waiting: false };
const bob: AppUser = { id: 'b', name: 'Bob', email: 'bob@example.com', role: 'user', enabled: true, owner: false, waiting: false };
const cy: AppUser = { id: 'c', name: 'Cy', email: 'cy@example.com', role: 'user', enabled: false, owner: false, waiting: false };
const dee: AppUser = { id: 'd', name: 'Dee', email: 'dee@example.com', role: 'admin', enabled: true, owner: false, waiting: false };
const fay: AppUser = { id: 'f', name: 'Fay', email: 'fay@example.com', role: 'admin', enabled: true, owner: false, waiting: false };

const eve: AppUser = { id: 'e', name: 'Eve', email: 'eve@example.com', role: 'user', enabled: false, owner: false, waiting: true };

const signedIn = (user: AppUser): Me => ({ id: user.id, name: user.name, admin: user.role === 'admin', mode: 'local' });

describe('UsersComponent', () => {
  let fixture: ComponentFixture<UsersComponent>;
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
  const rows = () => Array.from(page().querySelectorAll<HTMLElement>('.user'));
  const row = (name: string) => rows().find(r => r.querySelector('.name')?.textContent?.trim() === name)!;
  const text = (r: HTMLElement, selector: string) => r.querySelector(selector)?.textContent?.trim();
  const buttons = (r: HTMLElement) => Array.from(r.querySelectorAll<HTMLButtonElement>('.actions button'), b => b.textContent?.trim());
  const button = (r: HTMLElement, label: string) =>
    Array.from(r.querySelectorAll<HTMLButtonElement>('button')).find(b => b.textContent?.trim() === label)!;

  /** Answers the list read, as the API would. */
  const answerList = async (body: object, status = 200) => {
    http.expectOne(request => request.method === 'GET' && request.url.endsWith('/Users'))
      .flush(body, { status, statusText: String(status) });
    await settle();
  };

  async function openPage(users: object = [ann, bob, cy], me: Me = signedIn(ann), status = 200) {
    fixture = TestBed.createComponent(UsersComponent);
    await settle();
    http.expectOne(request => request.url.endsWith('/Account/me')).flush(me);
    await answerList(users, status);
  }

  describe('the list', () => {
    it('example 2: lists the users with e-mail and role, marks the disabled one and the owner, and counts them', async () => {
      await openPage();

      expect(rows().map(r => text(r, '.name'))).toEqual(['Ann', 'Bob', 'Cy']);
      expect(rows().map(r => text(r, '.email'))).toEqual(['ann@example.com', 'bob@example.com', 'cy@example.com']);
      expect(rows().map(r => text(r, '.role'))).toEqual(['Admin', 'User', 'User']);
      expect(rows().map(r => text(r, '.disabled-mark') ?? '')).toEqual(['', '', 'Disabled']);
      expect(rows().map(r => text(r, '.owner-mark') ?? '')).toEqual(['Owner', '', '']);
      expect(status()).toBe('3 users');
    });

    it('example 3: offers no change the API refuses for the owner, and on the own row neither Disable nor Remove admin (R65)', async () => {
      await openPage([ann, bob, cy, dee], signedIn(dee));

      expect(buttons(row('Ann'))).toEqual([]);
      expect(buttons(row('Dee'))).toEqual(['Reset password']);
      expect(buttons(row('Bob'))).toEqual(['Disable', 'Make admin', 'Reset password']);
      expect(buttons(row('Cy'))).toEqual(['Enable', 'Make admin', 'Reset password']);
    });

    it('example 3: shows no change buttons before it knows who is signed in', async () => {
      fixture = TestBed.createComponent(UsersComponent);
      await settle();
      await answerList([ann, bob]);

      expect(rows().map(buttons)).toEqual([[], []]);
    });

    it('example 3: says when it cannot tell who is signed in, and asks again on Retry', async () => {
      fixture = TestBed.createComponent(UsersComponent);
      await settle();
      http.expectOne(request => request.url.endsWith('/Account/me')).flush(null, { status: 500, statusText: 'Error' });
      await answerList([ann, bob]);

      expect(rows().map(buttons)).toEqual([[], []]);
      expect(status()).toBe('Could not tell who is signed in.');

      footer().querySelector<HTMLButtonElement>('button.retry')!.click();
      await settle();
      http.expectOne(request => request.url.endsWith('/Account/me')).flush(signedIn(ann));
      await answerList([ann, bob]);

      expect(buttons(row('Bob'))).toEqual(['Disable', 'Make admin', 'Reset password']);
      expect(footer().querySelector('button.retry')).toBeNull();
    });

    const failures: [number, string][] = [
      [403, 'Only admins can manage users.'],
      [404, 'Users exist only in local mode.'],
    ];
    for (const [code, message] of failures) {
      it(`example 4: says why on ${code}, with no Retry`, async () => {
        await openPage({}, signedIn(bob), code);

        expect(page().querySelector('.load-error')?.textContent?.trim()).toBe(message);
        expect(rows()).toEqual([]);
        expect(page().querySelector('.add-form')).withContext('no create form').toBeNull();
        expect(status()).toBe(message);
        expect(footer().querySelector('button.retry')).toBeNull();
      });
    }

    it('example 4: says the list could not be loaded and reads it again on Retry', async () => {
      await openPage({}, signedIn(ann), 500);

      expect(page().querySelector('.load-error')?.textContent?.trim()).toBe('Could not load the users.');
      expect(status()).toBe('Could not load the users.');

      footer().querySelector<HTMLButtonElement>('button.retry')!.click();
      await settle();
      await answerList([ann, bob]);

      expect(rows().map(r => text(r, '.name'))).toEqual(['Ann', 'Bob']);
      expect(page().querySelector('.load-error')).toBeNull();
      expect(footer().querySelector('button.retry')).toBeNull();
    });
  });

  const type = async (input: HTMLInputElement, value: string) => {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await settle();
  };
  const field = (name: string) => page().querySelector<HTMLInputElement>(`.add-form input.new-${name}`)!;
  const adminBox = () => page().querySelector<HTMLInputElement>('.add-form .new-admin input[type=checkbox]')!;
  const createButton = () => page().querySelector<HTMLButtonElement>('.add-form button.create')!;
  const fill = async (name: string, email: string, password: string) => {
    await type(field('name'), name);
    await type(field('email'), email);
    await type(field('password'), password);
  };

  describe('creating', () => {
    beforeEach(async () => await openPage([ann, bob]));

    it('example 5: keeps Create disabled until name, e-mail and password are filled; the role is user', async () => {
      expect(field('password').type).toBe('password');
      expect(adminBox().checked).withContext('role user').toBeFalse();
      expect(createButton().disabled).toBeTrue();

      await fill('Eve', 'eve@example.com', '');
      expect(createButton().disabled).toBeTrue();
      await fill('  ', 'eve@example.com', 'secret12');
      expect(createButton().disabled).toBeTrue();
      await fill('Eve', '', 'secret12');
      expect(createButton().disabled).toBeTrue();

      await fill('Eve', 'eve@example.com', 'secret12');
      expect(createButton().disabled).toBeFalse();
    });

    const eve: AppUser = { id: 'e', name: 'Eve', email: 'eve@example.com', role: 'admin', enabled: true, owner: false, waiting: false };
    const expectCreate = () => http.expectOne(request => request.method === 'POST' && request.url.endsWith('/Users'));

    it('example 6: creates the user with the trimmed name, empties the form and reads the list again', async () => {
      await fill(' Eve ', 'eve@example.com', 'secret12');
      adminBox().click();
      await settle();
      createButton().click();
      await settle();

      const post = expectCreate();
      expect(post.request.body).toEqual({ name: 'Eve', email: 'eve@example.com', password: 'secret12', role: 'admin' });
      expect(createButton().disabled).withContext('while the call runs').toBeTrue();

      post.flush(eve, { status: 201, statusText: 'Created' });
      await settle();
      await answerList([ann, bob, eve]);

      expect(rows().map(r => text(r, '.name'))).toEqual(['Ann', 'Bob', 'Eve']);
      expect([field('name').value, field('email').value, field('password').value]).toEqual(['', '', '']);
      expect(adminBox().checked).toBeFalse();
    });

    const refusals: [number, string][] = [
      [409, 'email: another account has this e-mail'],
      [400, 'password: at least 8 characters'],
    ];
    for (const [code, detail] of refusals) {
      it(`example 7: shows why the API refused (${code}), keeps every field and reads the list again`, async () => {
        await fill('Eve', 'bob@example.com', 'secret12');
        createButton().click();
        await settle();

        expectCreate().flush({ detail }, { status: code, statusText: String(code) });
        await settle();
        await answerList([ann, bob]);

        expect(page().querySelector('.add-error')?.textContent?.trim()).toBe(detail);
        expect([field('name').value, field('email').value, field('password').value]).toEqual(['Eve', 'bob@example.com', 'secret12']);
        expect(createButton().disabled).toBeFalse();
      });
    }

    it('example 7: says it could not create the user when the API gives no reason', async () => {
      await fill('Eve', 'eve@example.com', 'secret12');
      createButton().click();
      await settle();

      expectCreate().flush(null, { status: 500, statusText: 'Error' });
      await settle();
      await answerList([ann, bob]);

      expect(page().querySelector('.add-error')?.textContent?.trim()).toBe('Could not create Eve.');
    });
  });

  const dialog = () => document.querySelector<HTMLElement>('mat-dialog-container');
  const click = async (name: string, label: string) => {
    button(row(name), label).click();
    await settle();
  };
  const press = async (label: string) => {
    Array.from(dialog()!.querySelectorAll('button')).find(b => b.textContent!.trim() === label)!.click();
    await settle();
  };
  const expectPut = (id: string, what: string): TestRequest =>
    http.expectOne(request => request.method === 'PUT' && request.url.endsWith(`/Users/${id}/${what}`));
  const noPut = () => expect(http.match(request => request.method === 'PUT').length).toBe(0);
  const answerPut = async (put: TestRequest, status = 204, body: object | null = null) => {
    put.flush(body, { status, statusText: String(status) });
    await settle();
  };

  describe('enabling and disabling', () => {
    beforeEach(async () => await openPage([ann, bob, cy]));

    it('example 8: asks before Disable, naming the user, and sends nothing on Cancel (R66)', async () => {
      await click('Bob', 'Disable');
      expect(dialog()?.textContent).toContain('Bob');
      expect(dialog()?.textContent).toContain('signed out');

      await press('Cancel');

      expect(dialog()).toBeNull();
      noPut();
    });

    it('example 8: disables on confirm and reads the list again (R58)', async () => {
      await click('Bob', 'Disable');
      await press('Disable');

      const put = expectPut('b', 'enabled');
      expect(put.request.body).toEqual({ enabled: false });
      await answerPut(put);
      await answerList([ann, { ...bob, enabled: false }, cy]);

      expect(text(row('Bob'), '.disabled-mark')).toBe('Disabled');
      expect(buttons(row('Bob'))[0]).toBe('Enable');
    });

    it('example 8: enables without asking and reads the list again (R66)', async () => {
      await click('Cy', 'Enable');

      expect(dialog()).toBeNull();
      const put = expectPut('c', 'enabled');
      expect(put.request.body).toEqual({ enabled: true });
      await answerPut(put);
      await answerList([ann, bob, { ...cy, enabled: true }]);

      expect(text(row('Cy'), '.disabled-mark')).toBeUndefined();
    });
  });

  describe('approving a sign-up (USER-9)', () => {
    beforeEach(async () => await openPage([ann, cy, eve]));

    it('example 9: marks a waiting sign-up "Waiting for approval" with Approve, apart from a disabled user (R69)', async () => {
      expect(text(row('Eve'), '.waiting-mark')).toBe('Waiting for approval');
      expect(text(row('Eve'), '.disabled-mark')).toBeUndefined();
      expect(buttons(row('Eve'))[0]).toBe('Approve');
      expect(text(row('Cy'), '.disabled-mark')).toBe('Disabled');
      expect(text(row('Cy'), '.waiting-mark')).toBeUndefined();
      expect(buttons(row('Cy'))[0]).toBe('Enable');
    });

    it('example 9: approves without asking, enabling the user, and reads the list again (R69)', async () => {
      await click('Eve', 'Approve');

      expect(dialog()).toBeNull();
      const put = expectPut('e', 'enabled');
      expect(put.request.body).toEqual({ enabled: true });
      await answerPut(put);
      await answerList([ann, cy, { ...eve, enabled: true, waiting: false }]);

      expect(text(row('Eve'), '.waiting-mark')).toBeUndefined();
      expect(buttons(row('Eve'))[0]).toBe('Disable');
    });
  });

  describe('roles', () => {
    beforeEach(async () => await openPage([ann, bob, dee, fay], signedIn(dee)));

    it('example 9: makes a user admin without asking and reads the list again (R60, R66)', async () => {
      await click('Bob', 'Make admin');

      expect(dialog()).toBeNull();
      const put = expectPut('b', 'role');
      expect(put.request.body).toEqual({ role: 'admin' });
      await answerPut(put);
      await answerList([ann, { ...bob, role: 'admin' }, dee, fay]);

      expect(text(row('Bob'), '.role')).toBe('Admin');
      expect(buttons(row('Bob'))).toEqual(['Disable', 'Remove admin', 'Reset password']);
    });

    it('example 9: asks before Remove admin and sends nothing on Cancel (R66)', async () => {
      await click('Fay', 'Remove admin');
      expect(dialog()?.textContent).toContain('Fay');

      await press('Cancel');

      noPut();
    });

    it('example 9: removes admin on confirm and reads the list again (R60)', async () => {
      await click('Fay', 'Remove admin');
      await press('Remove admin');

      const put = expectPut('f', 'role');
      expect(put.request.body).toEqual({ role: 'user' });
      await answerPut(put);
      await answerList([ann, bob, dee, { ...fay, role: 'user' }]);

      expect(text(row('Fay'), '.role')).toBe('User');
    });
  });

  describe('resetting a password', () => {
    beforeEach(async () => await openPage([ann, bob, cy]));

    const passwordField = () => row('Bob').querySelector<HTMLInputElement>('input.reset-password-field');
    const save = () => row('Bob').querySelector<HTMLButtonElement>('.reset-form button.save')!;
    const notice = () => page().querySelector('.notice')?.textContent?.trim();

    it('example 10: opens a password field in the row, which Escape closes without sending', async () => {
      await click('Bob', 'Reset password');

      expect(passwordField()?.type).toBe('password');
      expect(save().disabled).toBeTrue();

      passwordField()!.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
      await settle();

      expect(passwordField()).toBeNull();
      noPut();
    });

    it('example 10: sends the new password, closes the field and says the user is signed out (R59)', async () => {
      await click('Bob', 'Reset password');
      await type(passwordField()!, 'newsecret');
      save().click();
      await settle();

      const put = expectPut('b', 'password');
      expect(put.request.body).toEqual({ password: 'newsecret' });
      await answerPut(put);
      await answerList([ann, bob, cy]);

      expect(passwordField()).toBeNull();
      expect(notice()).toBe("Bob's password was reset; they are signed out.");
    });

    it('example 10: shows why a password was refused in the field, which stays open', async () => {
      await click('Bob', 'Reset password');
      await type(passwordField()!, 'short');
      save().click();
      await settle();

      await answerPut(expectPut('b', 'password'), 400, { detail: 'password: at least 8 characters' });
      await answerList([ann, bob, cy]);

      expect(passwordField()?.value).toBe('short');
      expect(row('Bob').querySelector('.reset-error')?.textContent?.trim()).toBe('password: at least 8 characters');
      expect(notice()).toBeUndefined();
    });

    it('example 11: closes the field and says the user no longer exists on 404', async () => {
      await click('Bob', 'Reset password');
      await type(passwordField()!, 'newsecret');
      save().click();
      await settle();

      await answerPut(expectPut('b', 'password'), 404, { detail: 'No such user' });
      await answerList([ann, cy]);

      expect(page().querySelector('.action-error')?.textContent?.trim()).toBe('This user no longer exists.');
      expect(page().querySelector('input.reset-password-field')).toBeNull();
    });
  });

  describe('a change that fails', () => {
    beforeEach(async () => await openPage([ann, bob, cy]));

    const actionError = () => page().querySelector('.action-error')?.textContent?.trim();
    const cases: [string, number, object | null, string][] = [
      ['is gone (404)', 404, { detail: 'No such user' }, 'This user no longer exists.'],
      ['is refused (409)', 409, { detail: 'The owner stays admin' }, 'The owner stays admin'],
      ['fails (500)', 500, null, 'Could not change Cy.'],
    ];
    for (const [what, code, body, message] of cases) {
      it(`example 11: says why when a change ${what} and reads the list again`, async () => {
        await click('Cy', 'Enable');

        await answerPut(expectPut('c', 'enabled'), code, body);
        await answerList([ann, bob, cy]);

        expect(actionError()).toBe(message);
      });
    }

    it('example 11: clears the last error on the next change', async () => {
      await click('Cy', 'Enable');
      await answerPut(expectPut('c', 'enabled'), 500);
      await answerList([ann, bob, cy]);

      await click('Bob', 'Make admin');

      expect(actionError()).toBeUndefined();
    });
  });
});
