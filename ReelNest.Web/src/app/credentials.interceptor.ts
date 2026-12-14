import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AppConfig } from './app-config';

/**
 * Calls to the API carry the browser's cookies, which is how the API knows the current profile (R47).
 * Same-origin calls (nginx, the dev proxy) send them anyway; a frontend whose API is on another origin needs this.
 * Nothing else gets credentials: not `config.json`, not other sites.
 */
export const credentialsInterceptor: HttpInterceptorFn = (request, next) => {
  const api = inject(AppConfig).apiUrl;
  const toApi = request.url === api || request.url.startsWith(api + '/');
  return next(toApi ? request.clone({ withCredentials: true }) : request);
};
