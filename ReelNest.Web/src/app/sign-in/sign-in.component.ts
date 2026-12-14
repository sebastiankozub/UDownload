import { Component, ElementRef, OnInit, ViewChild, inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Location } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { catchError, map, of, switchMap } from 'rxjs';
import { PAGE_LOAD } from '../page-load';
import { refusal } from '../refusal';
import { ReelNestApiService } from '../service/reelnest-api.service';
import { safeReturnUrl } from './sign-in-return';

/** What the page shows: the sign-in form, the sign-up form, or the note after a sign-up that waits for an admin. */
type View = 'sign-in' | 'sign-up' | 'signed-up';

/**
 * The sign-in page (`/sign-in`, `local` mode): e-mail and password, then a full load of the return address (R63, R64).
 * Opened while the API already knows the user (`none` mode, or signed in), it goes straight there.
 * When `LOCAL_SIGNUP` allows it, the same page also signs people up (R71).
 */
@Component({
  selector: 'app-sign-in',
  templateUrl: './sign-in.component.html',
  styleUrl: './sign-in.component.css',
  standalone: false,
})
export class SignInComponent implements OnInit {
  name = '';
  email = '';
  password = '';
  /** Until `Account/me` has answered the form stays hidden. */
  checking = true;
  busy = false;
  error = '';
  view: View = 'sign-in';
  /** Whether `Account/signup` answered `approval` or `open` (R71). */
  signUpOffered = false;

  /** The cursor goes to the first field as soon as a form shows. */
  @ViewChild('firstField') set firstField(field: ElementRef<HTMLInputElement> | undefined) {
    // After this change detection: focusing during it changes the form field's state mid-check (NG0100).
    if (field)
      Promise.resolve().then(() => field.nativeElement.focus());
  }

  private readonly api = inject(ReelNestApiService);
  private readonly location = inject(Location);
  private readonly pageLoad = inject(PAGE_LOAD);
  private readonly returnUrl = safeReturnUrl(inject(ActivatedRoute).snapshot.queryParamMap.get('returnUrl'));

  ngOnInit() {
    this.api.getMe().subscribe({
      next: () => this.goBack(),
      error: () => {
        this.checking = false;
        this.api.getSignUp().subscribe({
          next: setting => this.signUpOffered = setting.signUp === 'approval' || setting.signUp === 'open',
          error: () => this.signUpOffered = false,
        });
      },
    });
  }

  get canSignIn() {
    return !this.busy && this.email.trim() !== '' && this.password !== '';
  }

  get canSignUp() {
    return this.canSignIn && this.name.trim() !== '';
  }

  /** Switches forms: the e-mail stays, a password never crosses from one form to the other. */
  show(view: View) {
    this.view = view;
    this.error = '';
    this.password = '';
  }

  signIn() {
    if (!this.canSignIn)
      return;
    this.start();
    this.api.signIn(this.email.trim(), this.password).pipe(switchMap(() => this.confirmSession())).subscribe({
      next: () => this.goBack(),
      error: (error: unknown) => this.failed(error, refused => {
        if (refused.status === 401 || refused.status === 403) {
          this.error = refused.status === 401 ? 'Wrong e-mail or password' : refusal(refused, 'This account is not enabled. Ask an admin.');
          this.password = '';
        } else {
          this.error = 'Cannot sign in now. Try again later.';
        }
      }),
    });
  }

  /** An enabled sign-up (`open`) enters the app as a sign-in does; one waiting for an admin says so (R68). */
  signUp() {
    if (!this.canSignUp)
      return;
    this.start();
    this.api.signUp(this.name.trim(), this.email.trim(), this.password).pipe(
      switchMap(signedUp => signedUp.enabled ? this.confirmSession().pipe(map(() => true)) : of(false)),
    ).subscribe({
      next: entered => {
        if (entered)
          return this.goBack();
        this.busy = false;
        this.show('signed-up');
      },
      error: (error: unknown) => {
        // The account exists and is enabled: signing up again could only be refused, so the way on is to sign in.
        if (!(error instanceof HttpErrorResponse)) {
          this.busy = false;
          this.show('sign-in');
          this.error = 'Your account was created, but this browser kept no session. Allow cookies for this site, then sign in.';
          return;
        }
        this.failed(error, refused => {
          this.error = [400, 403, 409].includes(refused.status)
            ? refusal(refused, 'Cannot sign up now. Try again later.')
            : 'Cannot sign up now. Try again later.';
        });
      },
    });
  }

  private start() {
    this.busy = true;
    this.error = '';
  }

  /**
   * `Account/me` after a call that should leave a session: a 2xx is not enough, the browser may have refused the
   * session cookie, and the reload would only come back here.
   */
  private confirmSession() {
    return this.api.getMe().pipe(catchError(() => {
      throw new Error('no session');
    }));
  }

  /** The call's own refusal goes to `refused`; a session the browser did not keep gets its own message. */
  private failed(error: unknown, refused: (error: HttpErrorResponse) => void) {
    this.busy = false;
    if (error instanceof HttpErrorResponse)
      refused(error);
    else
      this.error = 'Signed in, but this browser kept no session. Allow cookies for this site and try again.';
  }

  private goBack() {
    this.pageLoad(this.location.prepareExternalUrl(this.returnUrl));
  }
}
