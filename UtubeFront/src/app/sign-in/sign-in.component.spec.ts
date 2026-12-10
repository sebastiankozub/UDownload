import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { FormsModule } from '@angular/forms';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { provideNoopAnimations } from '@angular/platform-browser/animations';

import { PAGE_LOAD } from '../page-load';
import { SignInComponent } from './sign-in.component';

const ann = { id: 'a', name: 'Ann', admin: false, mode: 'local' };

describe('SignInComponent (AUTH-11)', () => {
  let loads: string[];

  beforeEach(async () => {
    loads = [];
    await TestBed.configureTestingModule({
      imports: [FormsModule, MatButtonModule, MatFormFieldModule, MatInputModule],
      declarations: [SignInComponent],
      providers: [
        provideHttpClient(), provideHttpClientTesting(), provideNoopAnimations(),
        provideRouter([{ path: 'sign-in', component: SignInComponent }]),
        { provide: PAGE_LOAD, useValue: (url: string) => loads.push(url) },
      ],
    }).compileComponents();
  });

  /** Opens the page at `url`; `Account/me` answers 401 (not signed in) unless `me` is given. */
  async function open(url = '/sign-in?returnUrl=%2Fdownloads', me?: object) {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    const http = TestBed.inject(HttpTestingController);
    http.expectOne(request => request.url.endsWith('/Account/me'))
      .flush(me ?? {}, me ? undefined : { status: 401, statusText: 'Unauthorized' });
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();
    const page: HTMLElement = harness.routeNativeElement!;
    const field = (name: string) => page.querySelector<HTMLInputElement>(`input[name=${name}]`);
    const type = async (name: string, value: string) => {
      field(name)!.value = value;
      field(name)!.dispatchEvent(new Event('input'));
      harness.detectChanges();
      await harness.fixture.whenStable();
    };
    const button = () => page.querySelector<HTMLButtonElement>('button[type=submit]');
    const submit = async () => {
      page.querySelector('form')!.dispatchEvent(new Event('submit'));
      harness.detectChanges();
      await harness.fixture.whenStable();
    };
    const signIns = () => http.match(request => request.method === 'POST' && request.url.endsWith('/Account/signin'));
    /** Answers the one sign-in call sent; `match` takes it off the list, so check its body here. */
    const answer = async (status: number, body: object | null = null, check?: (sent: unknown) => void) => {
      const [request] = signIns();
      check?.(request.request.body);
      request.flush(body, { status, statusText: String(status) });
      harness.detectChanges();
      await harness.fixture.whenStable();
      harness.detectChanges();
    };
    /** Answers the `Account/me` asked after a sign-in, to see the browser kept the session. */
    const answerCheck = async (status: number) => {
      http.expectOne(request => request.url.endsWith('/Account/me'))
        .flush(status === 200 ? ann : {}, { status, statusText: String(status) });
      harness.detectChanges();
      await harness.fixture.whenStable();
      harness.detectChanges();
    };
    const message = () => page.querySelector<HTMLElement>('.sign-in-error')?.textContent?.trim();
    return { harness, page, http, field, type, button, submit, signIns, answer, answerCheck, message };
  }

  it('example 4: keeps Sign in off and sends nothing while the e-mail or password is empty', async () => {
    const app = await open();
    expect(app.button()?.disabled).toBeTrue();

    await app.type('email', 'ann@example.com');
    expect(app.button()?.disabled).toBeTrue();
    await app.submit();
    expect(app.signIns().length).toBe(0);

    await app.type('email', '');
    await app.type('password', 'secret12');
    expect(app.button()?.disabled).toBeTrue();
    await app.submit();
    expect(app.signIns().length).toBe(0);
  });

  it('example 5: signs in and loads the app afresh at the return address (R64)', async () => {
    const app = await open();
    await app.type('email', 'ann@example.com');
    await app.type('password', 'secret12');
    expect(app.button()?.disabled).toBeFalse();

    await app.submit();
    await app.answer(204, null, sent => expect(sent).toEqual({ email: 'ann@example.com', password: 'secret12' }));
    expect(loads).withContext('not before the session is confirmed').toEqual([]);
    await app.answerCheck(200);

    expect(loads).toEqual(['/downloads']);
  });

  it('example 5: says so when the browser kept no session after a sign-in', async () => {
    const app = await open();
    await app.type('email', 'ann@example.com');
    await app.type('password', 'secret12');

    await app.submit();
    await app.answer(204);
    await app.answerCheck(401);

    expect(app.message()).toBe('Signed in, but this browser kept no session. Allow cookies for this site and try again.');
    expect(app.button()?.disabled).toBeFalse();
    expect(loads).toEqual([]);
  });

  it('example 4: puts the cursor in the e-mail field', async () => {
    const app = await open();

    expect(document.activeElement).toBe(app.field('email'));
  });

  it('example 5: returns to Home for a return address outside the app (R63)', async () => {
    const app = await open('/sign-in?returnUrl=%2F%2Fevil.example');
    await app.type('email', 'ann@example.com');
    await app.type('password', 'secret12');

    await app.submit();
    await app.answer(204);
    await app.answerCheck(200);

    expect(loads).toEqual(['/']);
  });

  it('example 6: on a refused sign-in says so, keeps the e-mail and clears the password', async () => {
    const app = await open();
    await app.type('email', 'ann@example.com');
    await app.type('password', 'wrong-one');

    await app.submit();
    expect(app.button()?.disabled).withContext('while the call runs').toBeTrue();
    await app.answer(401, { title: 'Wrong e-mail or password', status: 401 });

    expect(app.message()).toBe('Wrong e-mail or password');
    expect(app.field('email')?.value).toBe('ann@example.com');
    expect(app.field('password')?.value).toBe('');
    expect(app.button()?.disabled).toBeTrue();
    expect(loads).toEqual([]);
  });

  for (const status of [0, 500]) {
    it(`example 7: when the API ${status ? 'fails' : 'cannot be reached'}, says to try later and keeps the form filled`, async () => {
      const app = await open();
      await app.type('email', 'ann@example.com');
      await app.type('password', 'secret12');

      await app.submit();
      await app.answer(status);

      expect(app.message()).toBe('Cannot sign in now. Try again later.');
      expect(app.field('email')?.value).toBe('ann@example.com');
      expect(app.field('password')?.value).toBe('secret12');
      expect(app.button()?.disabled).toBeFalse();
      expect(loads).toEqual([]);
    });
  }

  it('example 8: goes straight to the return address when the API already knows the user', async () => {
    const app = await open('/sign-in?returnUrl=%2Fdownloads', ann);

    expect(loads).toEqual(['/downloads']);
    expect(app.page.querySelector('form')).toBeNull();
  });
});
