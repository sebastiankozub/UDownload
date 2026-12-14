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
import { ChannelResult, VideoResult } from '../service/reelnest-api.service';
import { FakeStream } from '../testing/fake-stream';
import { fakeScreenSize } from '../testing/fake-screen-size';
import { VideoListComponent } from '../video-list/video-list.component';
import { ChannelSearchComponent } from './channel-search.component';

/** The page and the bottom bar, as `AppComponent` shows them; `open` false is like being on another page. */
@Component({
  template: `
    <app-channel-search *ngIf="open" />
    <footer><ng-template [cdkPortalOutlet]="bottomBar.content()" /></footer>`,
  standalone: false
})
class HostComponent {
  open = true;
  constructor(readonly bottomBar: BottomBar) {}
}

describe('ChannelSearchComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  let streams: FakeStream[];
  let screen: ReturnType<typeof fakeScreenSize>;

  const lofiGirl: ChannelResult = {
    id: 'UCSJ4gkVC6NrvII8umztf0Ow', title: 'Lofi Girl', handle: '@LofiGirl', followers: 15800000, verified: true,
  };
  const topic: ChannelResult = { id: 'UCi5YpRRZmwegT235crEZ2YQ', title: 'Lofi Girl - Topic', verified: false };
  const christmas: VideoResult = { id: 'v1', title: 'christmas lofi', viewCount: 536000 };
  const rainy: VideoResult = { id: 'v2', title: 'a rainy night', viewCount: 697000 };

  beforeEach(async () => {
    screen = fakeScreenSize('desktop');
    await TestBed.configureTestingModule({
      imports: [
        FormsModule, RouterModule.forRoot([]), PortalModule, ScrollingModule, NoopAnimationsModule,
        MatButtonModule, MatFormFieldModule, MatInputModule,
      ],
      declarations: [HostComponent, ChannelSearchComponent, VideoListComponent],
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
    return fixture.nativeElement.querySelector(`app-channel-search input[name="${name}"]`);
  }

  async function type(element: HTMLInputElement, value: string) {
    element.value = value;
    element.dispatchEvent(new Event('input'));
    await draw();
  }

  function text(selector: string): string {
    return (fixture.nativeElement.querySelector(selector)?.textContent ?? '').trim();
  }

  function texts(selector: string): string[] {
    return Array.from(fixture.nativeElement.querySelectorAll(selector))
      .map(element => (element as HTMLElement).textContent!.trim());
  }

  function button(label: string): HTMLButtonElement {
    const buttons: HTMLButtonElement[] = Array.from(fixture.nativeElement.querySelectorAll('button'));
    return buttons.find(candidate => candidate.textContent!.trim().startsWith(label))!;
  }

  function channelNames(): string[] {
    return texts('.channels .row .item-title');
  }

  function videoTitles(): string[] {
    return texts('.panel .list .row .title a');
  }

  async function search(): Promise<FakeStream> {
    button('Search').click();
    await draw();
    return streams[streams.length - 1];
  }

  /** Clicks a channel in the result list and returns the panel's stream. */
  async function openChannel(name: string): Promise<FakeStream> {
    const rows: HTMLElement[] = Array.from(fixture.nativeElement.querySelectorAll('.channels .row'));
    rows.find(row => row.querySelector('.item-title')!.textContent!.trim() === name)!.click();
    await draw();
    return streams[streams.length - 1];
  }

  async function searchWithResults(): Promise<FakeStream> {
    const stream = await search();
    stream.send(lofiGirl);
    stream.send(topic);
    stream.done();
    await draw();
    return stream;
  }

  it('asks for channels with phrase, count and title only', async () => {
    await type(input('query'), 'lofi');
    await type(input('count'), '25');
    await type(input('titleFilter'), 'girl');

    const stream = await search();

    const url = new URL(stream.url, location.href);
    expect(url.pathname).toBe('/api/Search/stream');
    expect(url.searchParams.get('q')).toBe('lofi');
    expect(url.searchParams.get('count')).toBe('25');
    expect(url.searchParams.get('type')).toBe('channel');
    expect(url.searchParams.get('title')).toBe('girl');
    expect(text('footer .status')).toBe('Searching...');
  });

  it('lists channels as they arrive with handle, followers and verified mark', async () => {
    await searchWithResults();

    expect(channelNames()).toEqual(['Lofi Girl', 'Lofi Girl - Topic']);
    expect(texts('.channels .row .item-sub')[0]).toContain('@LofiGirl');
    expect(texts('.channels .row .item-sub')[0]).toContain((15800000).toLocaleString());
    expect(texts('.channels .row .item-sub')[1]).toBe('-');
    expect(fixture.nativeElement.querySelectorAll('.channels .row .verified').length).toBe(1);
    expect(text('footer .status')).toBe('Done. Received 2 channel(s).');
  });

  it('opens a channel in the panel by its id', async () => {
    await searchWithResults();

    const panel = await openChannel('Lofi Girl');
    panel.send(christmas);
    panel.send(rainy);
    panel.done();
    await draw();

    const url = new URL(panel.url, location.href);
    expect(url.pathname).toBe('/api/Search/channel/stream');
    expect(url.searchParams.get('id')).toBe('UCSJ4gkVC6NrvII8umztf0Ow');
    expect(url.searchParams.get('count')).toBe('20');
    expect(text('.panel h2')).toBe('Lofi Girl');
    expect(videoTitles()).toEqual(['christmas lofi', 'a rainy night']);
    expect(text('.panel .panel-status')).toBe('Done. Received 2 video(s).');
  });

  it('keeps the results and the open panel when the page is left and opened again (R14)', async () => {
    const results = await searchWithResults();
    const panel = await openChannel('Lofi Girl');
    panel.send(christmas);
    await draw();

    await leaveAndComeBack();

    expect(results.closed).toBeTrue();
    expect(panel.closed).toBeFalse();
    expect(channelNames()).toEqual(['Lofi Girl', 'Lofi Girl - Topic']);
    expect(text('footer .status')).toBe('Done. Received 2 channel(s).');
    expect(text('.panel h2')).toBe('Lofi Girl');
    expect(videoTitles()).toEqual(['christmas lofi']);
    expect(text('.panel .panel-status')).toBe('Received 1 video(s)...');
    expect(streams.length).toBe(2);
  });

  it('opening another channel stops the first and clears the panel', async () => {
    await searchWithResults();
    const first = await openChannel('Lofi Girl');
    first.send(christmas);
    await draw();

    const second = await openChannel('Lofi Girl - Topic');

    expect(first.closed).toBeTrue();
    expect(new URL(second.url, location.href).searchParams.get('id')).toBe('UCi5YpRRZmwegT235crEZ2YQ');
    expect(text('.panel h2')).toBe('Lofi Girl - Topic');
    expect(videoTitles()).toEqual([]);
    expect(text('.panel .panel-status')).toBe('Loading channel...');
  });

  it('searches inside the opened channel with the panel phrase', async () => {
    await searchWithResults();
    const first = await openChannel('Lofi Girl');
    first.send(rainy);
    await draw();

    await type(input('panelPhrase'), ' live ');
    button('Load').click();
    await draw();
    const panel = streams[streams.length - 1];

    const url = new URL(panel.url, location.href);
    expect(first.closed).toBeTrue();
    expect(url.pathname).toBe('/api/Search/channel/stream');
    expect(url.searchParams.get('id')).toBe('UCSJ4gkVC6NrvII8umztf0Ow');
    expect(url.searchParams.get('count')).toBe('20');
    expect(url.searchParams.get('q')).toBe('live');
    expect(videoTitles()).toEqual([]);
  });

  it('a blank phrase lists the videos tab again; another channel opens without a phrase', async () => {
    await searchWithResults();
    await openChannel('Lofi Girl');
    await type(input('panelPhrase'), 'live');
    button('Load').click();
    await draw();
    const searching = streams[streams.length - 1];

    await type(input('panelPhrase'), '  ');
    button('Load').click();
    await draw();
    const videosTab = streams[streams.length - 1];

    expect(searching.closed).toBeTrue();
    expect(new URL(videosTab.url, location.href).searchParams.has('q')).toBeFalse();

    await type(input('panelPhrase'), 'live');
    const other = await openChannel('Lofi Girl - Topic');

    expect(input('panelPhrase').value).toBe('');
    expect(new URL(other.url, location.href).searchParams.has('q')).toBeFalse();
  });

  it('keeps the panel phrase and its results when the page is left and opened again (R14)', async () => {
    await searchWithResults();
    await openChannel('Lofi Girl');
    await type(input('panelPhrase'), 'christmas');
    button('Load').click();
    await draw();
    const panel = streams[streams.length - 1];
    panel.send(christmas);
    await draw();

    await leaveAndComeBack();

    expect(input('panelPhrase').value).toBe('christmas');
    expect(panel.closed).toBeFalse();
    expect(videoTitles()).toEqual(['christmas lofi']);
  });

  it('shows a channel without a videos tab as a panel failure', async () => {
    await searchWithResults();
    const panel = await openChannel('Lofi Girl - Topic');

    panel.fail({ kind: 'failed', message: '[youtube:tab] UCi5YpRRZmwegT235crEZ2YQ: This channel does not have a videos tab' });
    await draw();

    expect(text('.panel .panel-status'))
      .toBe('Channel failed: [youtube:tab] UCi5YpRRZmwegT235crEZ2YQ: This channel does not have a videos tab');
    expect(text('footer .status')).toBe('Done. Received 2 channel(s).');
  });

  const shown = (selector: string) => fixture.nativeElement.querySelector(`app-channel-search ${selector}`) !== null;

  it('shows the channels and the panel side by side, without Back, off a phone', async () => {
    await searchWithResults();
    await openChannel('Lofi Girl - Topic');

    expect(shown('.channels')).toBeTrue();
    expect(shown('.panel')).toBeTrue();
    expect(shown('.panel button.back')).toBeFalse();
  });

  describe('on a phone', () => {
    beforeEach(async () => {
      screen.set('phone');
      await draw();
    });

    it('shows only the channels until one is opened, then only its panel', async () => {
      await searchWithResults();
      expect(shown('.channels')).toBeTrue();
      expect(shown('.panel')).toBeFalse();

      await openChannel('Lofi Girl - Topic');

      expect(shown('.channels')).toBeFalse();
      expect(shown('.panel')).toBeTrue();
    });

    it('goes back to the channels with Back, and to the panel by opening one again', async () => {
      await searchWithResults();
      await openChannel('Lofi Girl - Topic');

      fixture.nativeElement.querySelector('.panel button.back').click();
      await draw();

      expect(shown('.channels')).toBeTrue();
      expect(shown('.panel')).toBeFalse();

      await openChannel('Lofi Girl - Topic');
      expect(shown('.panel')).toBeTrue();
    });
  });
});
