import { Component, OnInit, inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Location } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { PAGE_LOAD } from '../page-load';
import { UtubeApiService } from '../service/utube.service';
import { safeReturnUrl } from './sign-in-return';

/**
 * The sign-in page (`/sign-in`, `local` mode): e-mail and password, then a full load of the return address (R63, R64).
 * Opened while the API already knows the user (`none` mode, or signed in), it goes straight there.
 */
@Component({
  selector: 'app-sign-in',
  templateUrl: './sign-in.component.html',
  styleUrl: './sign-in.component.css',
  standalone: false,
})
export class SignInComponent implements OnInit {
  email = '';
  password = '';
  /** Until `Account/me` has answered the form stays hidden. */
  checking = true;
  busy = false;
  error = '';

  private readonly api = inject(UtubeApiService);
  private readonly location = inject(Location);
  private readonly pageLoad = inject(PAGE_LOAD);
  private readonly returnUrl = safeReturnUrl(inject(ActivatedRoute).snapshot.queryParamMap.get('returnUrl'));

  ngOnInit() {
    this.api.getMe().subscribe({
      next: () => this.goBack(),
      error: () => this.checking = false,
    });
  }

  get canSignIn() {
    return !this.busy && this.email.trim() !== '' && this.password !== '';
  }

  signIn() {
    if (!this.canSignIn)
      return;
    this.busy = true;
    this.error = '';
    this.api.signIn(this.email.trim(), this.password).subscribe({
      next: () => this.goBack(),
      error: (error: HttpErrorResponse) => {
        this.busy = false;
        if (error.status === 401) {
          this.error = 'Wrong e-mail or password';
          this.password = '';
        } else {
          this.error = 'Cannot sign in now. Try again later.';
        }
      },
    });
  }

  private goBack() {
    this.pageLoad(this.location.prepareExternalUrl(this.returnUrl));
  }
}
