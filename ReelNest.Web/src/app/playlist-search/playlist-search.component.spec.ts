import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { PortalModule } from '@angular/cdk/portal';
import { ScrollingModule } from '@angular/cdk/scrolling';
import { NoopAnimationsModule } from '@angular/platform-browser/animations';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { BottomBar } from '../bottom-bar';
import { EVENT_SOURCE } from '../search-stream';
import { PlaylistResult, VideoResult } from '../service/reelnest-api.service';
import { FakeStream } from '../testing/fake-stream';
import { fakeScreenSize } from '../testing/fake-screen-size';
import { VideoListComponent } from '../video-list/video-list.component';
import { PlaylistSearchComponent } from './playlist-search.component';

/** The page and the bottom bar, as `AppComponent` shows them; `open` false is like being on another page. */
@Component({
  template: `
    <app-playlist-search *ngIf="open" />
    <footer><ng-template [cdkPortalOutlet]="bottomBar.content()" /></footer>`,
  standalone: false
})
class HostComponent {
  open = true;
  constructor(readonly bottomBar: BottomBar) {}
}

describe('PlaylistSearchComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  let streams: FakeStream[];
  let screen: ReturnType<typeof fakeScreenSize>;

  const rain: PlaylistResult = { id: 'PLrain', title: 'Raining lofi', channel: 'the bootleg boy' };
  const flow: PlaylistResult = { id: 'RDflow', title: 'Lofi Flow State', channel: 'YouTube Music' };
  const osaka: VideoResult = { id: 'v1', title: 'Raining in Osaka', viewCount: 10 };
  const paris: VideoResult = { id: 'v2', title: 'Raining in Paris', viewCount: 1000 };

  beforeEach(async () => {
    screen = fakeScreenSize('desktop');
    await TestBed.configureTestingModule({
      imports: [
        FormsModule, RouterModule.forRoot([]), PortalModule, ScrollingModule, NoopAnimationsModule,
        MatButtonModule, MatFormFieldModule, MatInputModule,
      ],
      declarations: [HostComponent, PlaylistSearchComponent, VideoListComponent],
      providers: [
        screen.provider,
        provideHttpClient(),
        { provide: EVENT_SOURCE, useValue: (url: string) => {
          const stream = new FakeStream(url);
          streams.push(stream);
          return stream as unknown as EventSource;
        } },
      ],
    }).compileComponents();

    streams = [];

    fixture = TestBed.createComponent(HostComponent);
    const host: HTMLElement = fixture.nativeElement;
    host.style.display = 'flex';
    host.style.flexDirection = 'column';
    host.style.height = '800px';
    await draw();
  });

  async function draw() {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }

  async function leaveAndComeBack() {
    fixture.componentInstance.open = false;
    await draw();
    fixture.componentInstance.open = true;
    await draw();
  }

  function input(name: string): HTMLInputElement {
    return fixture.nativeElement.querySelector(`app-playlist-search input[name="${name}"]`);
  }

  async function type(element: HTMLInputElement, value: string) {
    element.value = value;
    element.dispatchEvent(new Event('input'));
    await draw();
  }

  function text(selector: string): string {
    return (fixture.nativeElement.querySelector(selector)?.textContent ?? '').trim();
  }

  function button(label: string): HTMLButtonElement {
    const buttons: HTMLButtonElement[] = Array.from(fixture.nativeElement.querySelectorAll('button'));
    return buttons.find(candidate => candidate.textContent!.trim().startsWith(label))!;
  }

  function playlistTitles(): string[] {
    return Array.from(fixture.nativeElement.querySelectorAll('.playlists .row .playlist-title'))
      .map(title => (title as HTMLElement).textContent!.trim());
  }

  function videoTitles(): string[] {
    return Array.from(fixture.nativeElement.querySelectorAll('.panel .list .row .title a'))
      .map(link => (link as HTMLElement).textContent!.trim());
  }

  async function search(): Promise<FakeStream> {
    button('Search').click();
    await draw();
    return streams[streams.length - 1];
  }

  /** Clicks a playlist in the result list and returns the panel's stream. */
  async function openPlaylist(title: string): Promise<FakeStream> {
    const rows: HTMLElement[] = Array.from(fixture.nativeElement.querySelectorAll('.playlists .row'));
    rows.find(row => row.textContent!.includes(title))!.click();
    await draw();
    return streams[streams.length - 1];
  }

  async function searchWithResults(): Promise<FakeStream> {
    const stream = await search();
    stream.send(rain);
    stream.send(flow);
    stream.done();
    await draw();
    return stream;
  }

  it('asks for playlists with phrase, count and title only', async () => {
    await type(input('query'), 'lofi');
    await type(input('count'), '25');
    await type(input('titleFilter'), 'rain');

    const stream = await search();

    const url = new URL(stream.url, location.href);
    expect(url.pathname).toBe('/api/Search/stream');
    expect(url.searchParams.get('q')).toBe('lofi');
    expect(url.searchParams.get('count')).toBe('25');
    expect(url.searchParams.get('type')).toBe('playlist');
    expect(url.searchParams.get('title')).toBe('rain');
    expect(text('footer .status')).toBe('Searching...');
  });

  it('lists playlists as they arrive', async () => {
    await searchWithResults();

    expect(playlistTitles()).toEqual(['Raining lofi', 'Lofi Flow State']);
    expect(text('footer .status')).toBe('Done. Received 2 playlist(s).');
  });

  it('opens a playlist in the panel by its id', async () => {
    await searchWithResults();

    const panel = await openPlaylist('Raining lofi');
    panel.send(osaka);
    panel.send(paris);
    panel.done(JSON.stringify({ playlistCount: 29 }));
    await draw();

    const url = new URL(panel.url, location.href);
    expect(url.pathname).toBe('/api/Search/playlist/stream');
    expect(url.searchParams.get('id')).toBe('PLrain');
    expect(url.searchParams.get('count')).toBe('20');
    expect(text('.panel h2')).toBe('Raining lofi');
    expect(videoTitles()).toEqual(['Raining in Osaka', 'Raining in Paris']);
    expect(text('.panel .panel-status')).toBe('Done. 2 of 29 video(s).');
  });

  it('keeps the results and the open panel when the page is left and opened again (R14)', async () => {
    const results = await searchWithResults();
    const panel = await openPlaylist('Raining lofi');
    panel.send(osaka);
    await draw();

    await leaveAndComeBack();

    expect(results.closed).toBeTrue();
    expect(panel.closed).toBeFalse();
    expect(playlistTitles()).toEqual(['Raining lofi', 'Lofi Flow State']);
    expect(text('footer .status')).toBe('Done. Received 2 playlist(s).');
    expect(text('.panel h2')).toBe('Raining lofi');
    expect(videoTitles()).toEqual(['Raining in Osaka']);
    expect(text('.panel .panel-status')).toBe('Received 1 video(s)...');
    expect(streams.length).toBe(2);
  });

  it('opening another playlist stops the first and clears the panel', async () => {
    await searchWithResults();
    const first = await openPlaylist('Raining lofi');
    first.send(osaka);
    await draw();

    const second = await openPlaylist('Lofi Flow State');

    expect(first.closed).toBeTrue();
    expect(new URL(second.url, location.href).searchParams.get('id')).toBe('RDflow');
    expect(text('.panel h2')).toBe('Lofi Flow State');
    expect(videoTitles()).toEqual([]);
    expect(text('.panel .panel-status')).toBe('Loading playlist...');
  });

  it('closes the panel stream even when the done data cannot be read', async () => {
    await searchWithResults();
    const panel = await openPlaylist('Raining lofi');
    panel.send(osaka);

    panel.done('complete');
    await draw();

    expect(panel.closed).toBeTrue();
    expect(text('.panel .panel-status')).toBe('Done. Received 1 video(s).');
  });

  it('shows a panel failure in the panel', async () => {
    await searchWithResults();
    const panel = await openPlaylist('Raining lofi');

    panel.fail({ kind: 'failed', message: 'Unable to download API page: HTTP Error 400: Bad Request' });
    await draw();

    expect(text('.panel .panel-status')).toBe('Playlist failed: Unable to download API page: HTTP Error 400: Bad Request');
    expect(text('footer .status')).toBe('Done. Received 2 playlist(s).');
  });

  const shown = (selector: string) => fixture.nativeElement.querySelector(`app-playlist-search ${selector}`) !== null;

  it('shows the playlists and the panel side by side, without Back, off a phone', async () => {
    await searchWithResults();
    await openPlaylist('Raining lofi');

    expect(shown('.playlists')).toBeTrue();
    expect(shown('.panel')).toBeTrue();
    expect(shown('.panel button.back')).toBeFalse();
  });

  describe('on a phone', () => {
    beforeEach(async () => {
      screen.set('phone');
      await draw();
    });

    it('shows only the playlists until one is opened, then only its panel', async () => {
      await searchWithResults();
      expect(shown('.playlists')).toBeTrue();
      expect(shown('.panel')).toBeFalse();

      await openPlaylist('Raining lofi');

      expect(shown('.playlists')).toBeFalse();
      expect(shown('.panel')).toBeTrue();
    });

    it('goes back to the playlists with Back, and to the panel by opening one again', async () => {
      await searchWithResults();
      await openPlaylist('Raining lofi');

      fixture.nativeElement.querySelector('.panel button.back').click();
      await draw();

      expect(shown('.playlists')).toBeTrue();
      expect(shown('.panel')).toBeFalse();

      await openPlaylist('Raining lofi');
      expect(shown('.panel')).toBeTrue();
    });
  });
});
