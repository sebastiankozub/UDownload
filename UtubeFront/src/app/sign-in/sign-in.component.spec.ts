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
    /** Answers the `Account/signup` the page asks once it shows the form: a setting, or a failure status. */
    const answerSetting = async (setting: string | number) => {
      http.expectOne(request => request.method === 'GET' && request.url.endsWith('/Account/signup'))
        .flush(typeof setting === 'string' ? { signUp: setting } : {},
          typeof setting === 'string' ? undefined : { status: setting, statusText: String(setting) });
      harness.detectChanges();
      await harness.fixture.whenStable();
      harness.detectChanges();
    };
    const click = async (selector: string) => {
      page.querySelector<HTMLButtonElement>(selector)!.click();
      harness.detectChanges();
      await harness.fixture.whenStable();
      harness.detectChanges();
    };
    const signUps = () => http.match(request => request.method === 'POST' && request.url.endsWith('/Account/signup'));
    /** Answers the one sign-up call sent, checking its body first. */
    const answerSignUp = async (status: number, body: object | null = null, check?: (sent: unknown) => void) => {
      const [request] = signUps();
      check?.(request.request.body);
      request.flush(body, { status, statusText: String(status) });
      harness.detectChanges();
      await harness.fixture.whenStable();
      harness.detectChanges();
    };
    const heading = () => page.querySelector('h1')?.textContent?.trim();
    const note = () => page.querySelector<HTMLElement>('.signed-up')?.textContent?.trim();
    return { harness, page, http, field, type, button, submit, signIns, answer, answerCheck, message,
      answerSetting, click, signUps, answerSignUp, heading, note };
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

  describe('sign-up (AUTH-10)', () => {
    /** The sign-in page with the sign-up setting answered and the sign-up form open, filled in. */
    async function signUpForm() {
      const app = await open();
      await app.answerSetting('approval');
      await app.click('.sign-up-link');
      await app.type('name', ' Eve ');
      await app.type('email', ' eve@example.com ');
      await app.type('password', 'secret12');
      return app;
    }

    for (const setting of ['approval', 'open']) {
      it(`example 7: offers "Create an account" when the setting is ${setting} (R71)`, async () => {
        const app = await open();
        await app.answerSetting(setting);

        expect(app.page.querySelector('.sign-up-link')?.textContent?.trim()).toBe('Create an account');
      });
    }

    for (const setting of ['off', 404, 500, 0]) {
      it(`example 7: offers no sign-up when Account/signup answers ${setting} (R71)`, async () => {
        const app = await open();
        await app.answerSetting(setting);

        expect(app.page.querySelector('.sign-up-link')).toBeNull();
        expect(app.heading()).toBe('Sign in');
      });
    }

    it('example 7: swaps in the sign-up form with the cursor on the name, and back', async () => {
      const app = await open();
      await app.answerSetting('open');

      await app.click('.sign-up-link');

      expect(app.heading()).toBe('Create an account');
      expect(app.field('name')).not.toBeNull();
      expect(document.activeElement).toBe(app.field('name'));
      expect(app.button()?.textContent?.trim()).toBe('Create account');
      await app.click('.back');
      expect(app.heading()).toBe('Sign in');
      expect(app.field('name')).toBeNull();
    });

    it('example 7: keeps Create account off while a field is empty or the call runs', async () => {
      const app = await open();
      await app.answerSetting('approval');
      await app.click('.sign-up-link');
      await app.type('name', 'Eve');
      await app.type('email', 'eve@example.com');
      expect(app.button()?.disabled).toBeTrue();
      await app.submit();
      expect(app.signUps().length).toBe(0);

      await app.type('password', 'secret12');
      expect(app.button()?.disabled).toBeFalse();
      await app.submit();
      expect(app.button()?.disabled).withContext('while the call runs').toBeTrue();
    });

    it('example 8: a sign-up waiting for an admin says so and offers Back to sign in', async () => {
      const app = await signUpForm();

      await app.submit();
      await app.answerSignUp(201, { enabled: false },
        sent => expect(sent).toEqual({ name: 'Eve', email: 'eve@example.com', password: 'secret12' }));

      expect(app.note()).toBe('Your account was created. An admin has to enable it before you can sign in.');
      expect(app.page.querySelector('form')).toBeNull();
      expect(app.page.querySelector('.back')).not.toBeNull();
      expect(loads).toEqual([]);
    });

    it('example 8: an enabled sign-up loads the app afresh at the return address, as a sign-in (R64)', async () => {
      const app = await signUpForm();

      await app.submit();
      await app.answerSignUp(201, { enabled: true });
      expect(loads).withContext('not before the session is confirmed').toEqual([]);
      await app.answerCheck(200);

      expect(loads).toEqual(['/downloads']);
    });

    for (const status of [400, 403, 409]) {
      it(`example 8: a refused sign-up (${status}) shows the API's reason and keeps every field`, async () => {
        const app = await signUpForm();

        await app.submit();
        await app.answerSignUp(status, { detail: 'email: Another user has this e-mail' });

        expect(app.message()).toBe('email: Another user has this e-mail');
        expect(app.field('name')?.value).toBe(' Eve ');
        // An e-mail input trims its own value in the browser.
        expect(app.field('email')?.value).toBe('eve@example.com');
        expect(app.field('password')?.value).toBe('secret12');
        expect(app.button()?.disabled).toBeFalse();
      });
    }

    for (const status of [0, 500]) {
      it(`example 8: when the API ${status ? 'fails' : 'cannot be reached'}, says to try later`, async () => {
        const app = await signUpForm();

        await app.submit();
        await app.answerSignUp(status);

        expect(app.message()).toBe('Cannot sign up now. Try again later.');
        expect(app.field('password')?.value).toBe('secret12');
      });
    }

    it('review: switching forms keeps the e-mail but never carries a password across', async () => {
      const app = await open();
      await app.answerSetting('approval');
      await app.type('email', 'eve@example.com');
      await app.type('password', 'sign-in-secret');

      await app.click('.sign-up-link');
      expect(app.field('email')?.value).toBe('eve@example.com');
      expect(app.field('password')?.value).toBe('');

      await app.type('password', 'sign-up-secret');
      await app.click('.back');
      expect(app.field('password')?.value).toBe('');
    });

    it('review: the form switches are off while a call runs', async () => {
      const app = await open();
      await app.answerSetting('approval');
      await app.type('email', 'eve@example.com');
      await app.type('password', 'secret12');
      await app.submit();
      expect(app.page.querySelector<HTMLButtonElement>('.sign-up-link')?.disabled).withContext('during sign-in').toBeTrue();
      await app.answer(401);

      await app.click('.sign-up-link');
      await app.type('name', 'Eve');
      await app.type('password', 'secret12');
      await app.submit();
      expect(app.page.querySelector<HTMLButtonElement>('.back')?.disabled).withContext('during sign-up').toBeTrue();
    });

    it('review: an enabled sign-up whose session the browser did not keep goes to sign in, e-mail kept', async () => {
      const app = await signUpForm();

      await app.submit();
      await app.answerSignUp(201, { enabled: true });
      await app.answerCheck(401);

      expect(app.heading()).toBe('Sign in');
      expect(app.message()).toBe('Your account was created, but this browser kept no session. Allow cookies for this site, then sign in.');
      expect(app.field('email')?.value).toBe('eve@example.com');
      expect(app.field('password')?.value).toBe('');
      expect(loads).toEqual([]);
    });

    it('example 9: a sign-in refused with 403 shows the reason and clears the password (R70)', async () => {
      const app = await open();
      await app.type('email', 'eve@example.com');
      await app.type('password', 'secret12');

      await app.submit();
      await app.answer(403, { detail: 'This account is not enabled. Ask an admin.' });

      expect(app.message()).toBe('This account is not enabled. Ask an admin.');
      expect(app.field('password')?.value).toBe('');
      expect(loads).toEqual([]);
    });

    it('USER-9 example 10: a waiting sign-up signing in is told it waits, and the password is cleared (R69)', async () => {
      const app = await open();
      await app.type('email', 'eve@example.com');
      await app.type('password', 'secret12');

      await app.submit();
      await app.answer(403, { detail: "Your account is waiting for an admin's approval." });

      expect(app.message()).toBe("Your account is waiting for an admin's approval.");
      expect(app.field('password')?.value).toBe('');
      expect(loads).toEqual([]);
    });
  });
});
