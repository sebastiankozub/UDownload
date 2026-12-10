import { TestBed } from '@angular/core/testing';
import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Location } from '@angular/common';
import { provideLocationMocks } from '@angular/common/testing';
import { Router, provideRouter } from '@angular/router';

import { AppConfig } from './app-config';
import { unauthorizedInterceptor } from './unauthorized.interceptor';

describe('unauthorizedInterceptor (R62)', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let router: Router;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([unauthorizedInterceptor])),
        provideHttpClientTesting(),
        provideRouter([{ path: '**', children: [] }]),
        provideLocationMocks(),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    TestBed.inject(AppConfig).apiUrl = '/api';
  });

  afterEach(() => backend.verify());

  /** Calls `url` on page `page`, answers with `status` and gives back what the caller saw. */
  async function call(page: string, url: string, status: number, method: 'GET' | 'POST' = 'GET') {
    await router.navigateByUrl(page);
    let error: HttpErrorResponse | undefined;
    http.request(method, url).subscribe({ error: e => error = e });
    backend.expectOne(url).flush({}, { status, statusText: String(status) });
    await new Promise(resolve => setTimeout(resolve));
    return error;
  }

  it('sends the browser to the sign-in page with the page it was on, and the caller still gets the error', async () => {
    const error = await call('/downloads?sort=name', '/api/StreamStorage/files', 401);

    expect(router.url).toBe('/sign-in?returnUrl=%2Fdownloads%3Fsort%3Dname');
    expect(error?.status).toBe(401);
  });

  it('uses the address the app was opened at when the 401 comes before the first navigation', async () => {
    TestBed.inject(Location).go('/downloads');
    http.get('/api/Profiles').subscribe({ error: () => { } });

    backend.expectOne('/api/Profiles').flush({}, { status: 401, statusText: '401' });
    await new Promise(resolve => setTimeout(resolve));

    expect(router.url).toBe('/sign-in?returnUrl=%2Fdownloads');
  });

  it('stays put for a 401 before the first navigation when the app was opened at the sign-in page', async () => {
    TestBed.inject(Location).go('/sign-in?returnUrl=%2Fdownloads');
    http.get('/api/Profiles').subscribe({ error: () => { } });

    backend.expectOne('/api/Profiles').flush({}, { status: 401, statusText: '401' });
    await new Promise(resolve => setTimeout(resolve));

    expect(router.navigated).toBeFalse();
  });

  it('stays put for a 401 from the sign-in call itself', async () => {
    await call('/sign-in?returnUrl=%2Fdownloads', '/api/Account/signin', 401, 'POST');

    expect(router.url).toBe('/sign-in?returnUrl=%2Fdownloads');
  });

  it('stays put for a 401 on the sign-in page spelled with a trailing slash', async () => {
    await call('/sign-in/?returnUrl=%2Fdownloads', '/api/Account/me', 401);

    expect(router.url).toBe('/sign-in/?returnUrl=%2Fdownloads');
  });

  it('stays put for a 401 while on the sign-in page', async () => {
    await call('/sign-in?returnUrl=%2Fdownloads', '/api/Account/me', 401);

    expect(router.url).toBe('/sign-in?returnUrl=%2Fdownloads');
  });

  it('stays put for a 401 from outside the API', async () => {
    await call('/downloads', 'config.json', 401);

    expect(router.url).toBe('/downloads');
  });

  for (const status of [403, 500]) {
    it(`stays put for a ${status} from the API`, async () => {
      const error = await call('/downloads', '/api/StreamStorage/files', status);

      expect(router.url).toBe('/downloads');
      expect(error?.status).toBe(status);
    });
  }
});
