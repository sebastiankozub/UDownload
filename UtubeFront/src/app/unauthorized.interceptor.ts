import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Location } from '@angular/common';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AppConfig } from './app-config';
import { signInPath } from './sign-in/sign-in-return';

/**
 * An API call answered 401 sends the browser to the sign-in page with the page it was on as the return address (R62);
 * the caller still gets the error. Not for the sign-in call itself, whose 401 the page shows, nor while on the page.
 */
export const unauthorizedInterceptor: HttpInterceptorFn = (request, next) => {
  const api = inject(AppConfig).apiUrl;
  const router = inject(Router);
  const location = inject(Location);
  const toApi = request.url === api || request.url.startsWith(api + '/');
  return next(request).pipe(catchError((error: unknown) => {
    // The app's first calls go out before the first navigation, while `router.url` is still `/`: the browser's address is the page.
    const page = router.navigated ? router.url : location.path() || '/';
    const onSignIn = page.split(/[?#]/)[0] === signInPath;
    if (toApi && !onSignIn && error instanceof HttpErrorResponse && error.status === 401
      && request.url !== `${api}/Account/signin`)
      router.navigate([signInPath], { queryParams: { returnUrl: page } });
    return throwError(() => error);
  }));
};
