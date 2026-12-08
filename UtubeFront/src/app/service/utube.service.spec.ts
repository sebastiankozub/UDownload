import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';

import { AppConfig } from '../app-config';
import { UtubeApiService } from './utube.service';

describe('UtubeApiService', () => {
  let api: UtubeApiService;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient()] });
    TestBed.inject(AppConfig).apiUrl = 'http://nas:7101/api';
    api = TestBed.inject(UtubeApiService);
  });

  it('builds stream URLs on the API address', () => {
    expect(api.getSearchStreamUrl('cats', 50)).toMatch(/^http:\/\/nas:7101\/api\/Search\/stream\?/);
  });
});
