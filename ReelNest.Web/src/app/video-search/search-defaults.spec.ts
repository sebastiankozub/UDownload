import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ChannelSearchSession } from '../channel-search/channel-search-session';
import { PlaylistSearchSession } from '../playlist-search/playlist-search-session';
import { ProfileList } from '../profiles/profile-list';
import { Profile, SearchDefaults } from '../service/reelnest-api.service';
import { FakeStream } from '../testing/fake-stream';
import { SearchDefaultsOnPages } from './search-defaults';
import { EVENT_SOURCE, VideoSearchSession } from './video-search-session';

describe('SearchDefaultsOnPages (USER-10, R86)', () => {
  const chosen: SearchDefaults = {
    uploaded: 'week', length: 'long', features: ['hd'], order: 'views', sort: 'date', sortDirection: 'desc',
  };
  const none: SearchDefaults = {
    uploaded: null, length: null, features: [], order: null, sort: null, sortDirection: null,
  };
  const home = (searchDefaults: SearchDefaults, name = 'Home'): Profile =>
    ({ id: 'a', name, current: true, searchDefaults });
  const kids = (current: boolean): Profile => ({ id: 'b', name: 'Kids', current, searchDefaults: none });

  let http: HttpTestingController;
  let profiles: ProfileList;
  let video: VideoSearchSession;
  let playlist: PlaylistSearchSession;
  let channel: ChannelSearchSession;
  let streams: FakeStream[];

  beforeEach(() => {
    streams = [];
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: EVENT_SOURCE, useValue: (url: string) => { const stream = new FakeStream(url); streams.push(stream); return stream; } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    profiles = TestBed.inject(ProfileList);
    video = TestBed.inject(VideoSearchSession);
    playlist = TestBed.inject(PlaylistSearchSession);
    channel = TestBed.inject(ChannelSearchSession);
    TestBed.inject(SearchDefaultsOnPages);
  });

  /** The profile list as the API answers it, read again as after any change (R49). */
  function answer(list: Profile[]) {
    profiles.reload();
    http.expectOne(request => request.method === 'GET' && request.url.endsWith('/Profiles')).flush(list);
    TestBed.flushEffects();
  }

  const features = () => video.features.filter(feature => feature.selected).map(feature => feature.value);

  it('puts the current profile\'s defaults on the search pages', () => {
    answer([home(chosen), kids(false)]);

    expect(video.uploaded).toBe('week');
    expect(video.length).toBe('long');
    expect(features()).toEqual(['hd']);
    expect(video.order).toBe('views');
    expect(video.filterSummary()).toContain('this week');
    for (const list of [video.videoList, playlist.videoList, channel.videoList]) {
      expect(list.sortKey).toBe('date');
      expect(list.sortDirection).toBe('desc');
    }
  });

  it('keeps hand changes while the profile and its defaults stay the same', () => {
    answer([home(chosen), kids(false)]);
    video.length = 'short';
    video.features[0].selected = true;

    answer([home(chosen, 'Home renamed'), kids(false)]);

    expect(video.length).toBe('short');
    expect(features()).toEqual(['live', 'hd']);
  });

  it('puts new defaults of the current profile on the pages', () => {
    answer([home(none), kids(false)]);
    video.length = 'short';

    answer([home(chosen), kids(false)]);

    expect(video.length).toBe('long');
    expect(video.videoList.sortKey).toBe('date');
  });

  it('a profile switch puts that profile\'s defaults, a running search goes on', () => {
    answer([home(chosen), kids(false)]);
    video.query = 'cats';
    video.start();
    streams[0].send({ id: 'v1', title: 'Old cat', uploadDate: '20200101' });
    streams[0].send({ id: 'v2', title: 'New cat', uploadDate: '20240101' });
    expect(video.videoList.sorted.map(result => result.title)).toEqual(['New cat', 'Old cat']);

    answer([{ ...home(chosen), current: false }, kids(true)]);

    expect(video.uploaded).toBe('');
    expect(video.length).toBe('');
    expect(features()).toEqual([]);
    expect(video.order).toBe('');
    expect(video.filterSummary()).toBe('No filters');
    expect(video.isSearching).toBeTrue();
    expect(streams[0].closed).toBeFalse();
    expect(video.videoList.sortKey).toBe('relevance');
    expect(video.videoList.sorted.map(result => result.title)).toEqual(['Old cat', 'New cat']);
    expect(playlist.videoList.sortKey).toBe('relevance');
    expect(channel.videoList.sortKey).toBe('relevance');
  });

  it('does nothing before the profiles are read, nor for an older API without search defaults', () => {
    video.length = 'short';
    TestBed.flushEffects();
    expect(video.length).toBe('short');

    answer([{ id: 'a', name: 'Home', current: true }]);

    expect(video.length).toBe('');
  });
});
