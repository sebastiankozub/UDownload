import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { AppConfig } from './app-config';
import { credentialsInterceptor } from './credentials.interceptor';

describe('credentialsInterceptor (profile cookie, USER-5)', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let config: AppConfig;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([credentialsInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    config = TestBed.inject(AppConfig);
    config.apiUrl = 'https://localhost:7101/api';
  });

  afterEach(() => backend.verify());

  const credentialsOf = (url: string) => {
    http.get(url).subscribe();
    const request = backend.expectOne(url);
    request.flush({});
    return request.request.withCredentials;
  };

  it('sends credentials with every call to the API', () => {
    expect(credentialsOf('https://localhost:7101/api/Profiles')).toBeTrue();
    expect(credentialsOf('https://localhost:7101/api')).toBeTrue();
  });

  it('sends none to another address, to a look-alike path, or for config.json', () => {
    expect(credentialsOf('https://other.example/api/Profiles')).toBeFalse();
    expect(credentialsOf('https://localhost:7101/apiary')).toBeFalse();
    expect(credentialsOf('config.json')).toBeFalse();
  });

  it('works with the same-origin address', () => {
    config.apiUrl = '/api';

    expect(credentialsOf('/api/Profiles')).toBeTrue();
    expect(credentialsOf('config.json')).toBeFalse();
  });
});
