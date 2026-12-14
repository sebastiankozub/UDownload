import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { AppConfig } from './app-config';
import { ReelNestApiService } from './service/reelnest-api.service';

describe('AppConfig', () => {
  let config: AppConfig;
  let api: ReelNestApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    config = TestBed.inject(AppConfig);
    api = TestBed.inject(ReelNestApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  /** Starts the app with the given answer to `config.json`. */
  async function startWith(answer: (req: ReturnType<HttpTestingController['expectOne']>) => void): Promise<void> {
    const loading = config.load();
    answer(http.expectOne('config.json'));
    await loading;
  }

  it('uses the configured API address', async () => {
    await startWith(req => req.flush({ apiUrl: 'http://nas:7101/api' }));

    api.getDownloadedFiles().subscribe();

    http.expectOne('http://nas:7101/api/StreamStorage/files').flush([]);
  });

  it('falls back to /api when the config cannot be read', async () => {
    await startWith(req => req.flush('Not found', { status: 404, statusText: 'Not Found' }));
    expect(config.apiUrl).toBe('/api');

    await startWith(req => req.flush('<html>not json</html>'));
    expect(config.apiUrl).toBe('/api');
  });

  it('falls back to /api without an address', async () => {
    await startWith(req => req.flush({}));
    expect(config.apiUrl).toBe('/api');

    await startWith(req => req.flush({ apiUrl: '   ' }));
    expect(config.apiUrl).toBe('/api');
  });

  it('drops a trailing slash', async () => {
    await startWith(req => req.flush({ apiUrl: 'http://nas:7101/api/' }));

    api.getDownloadedFiles().subscribe();

    http.expectOne('http://nas:7101/api/StreamStorage/files').flush([]);
  });
});
