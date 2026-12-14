import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { PortalModule } from '@angular/cdk/portal';
import { ScrollingModule } from '@angular/cdk/scrolling';
import { NoopAnimationsModule } from '@angular/platform-browser/animations';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { BottomBar } from '../bottom-bar';
import { EVENT_SOURCE } from '../search-stream';
import { VideoResult } from '../service/reelnest-api.service';
import { FakeStream } from '../testing/fake-stream';
import { VideoListComponent } from '../video-list/video-list.component';
import { PasteUrlComponent } from './paste-url.component';

/** The page and the bottom bar, as `AppComponent` shows them; `open` false is like being on another page. */
@Component({
  template: `
    <app-paste-url *ngIf="open" />
    <footer><ng-template [cdkPortalOutlet]="bottomBar.content()" /></footer>`,
  standalone: false
})
class HostComponent {
  open = true;
  constructor(readonly bottomBar: BottomBar) {}
}

describe('PasteUrlComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  let streams: FakeStream[];

  const playlistLink = 'https://www.youtube.com/playlist?list=PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si&si=abc';
  const channelLink = 'https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow';
  const first: VideoResult = { id: 'a1', title: 'First video' };
  const second: VideoResult = { id: 'b2', title: 'Second video' };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        FormsModule, RouterModule.forRoot([]), PortalModule, ScrollingModule, NoopAnimationsModule,
        MatButtonModule, MatFormFieldModule, MatInputModule,
      ],
      declarations: [HostComponent, PasteUrlComponent, VideoListComponent],
      providers: [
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
    return fixture.nativeElement.querySelector(`app-paste-url input[${name}]`);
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

  function titles(): string[] {
    return Array.from(fixture.nativeElement.querySelectorAll('.list .row .title a'))
      .map(link => (link as HTMLElement).textContent!.trim());
  }

  /** Pastes a link, presses Load and returns the stream it opened. */
  async function load(link: string): Promise<FakeStream> {
    await type(input('name="url"'), link);
    button('Load').click();
    await draw();
    return streams[streams.length - 1];
  }

  it('loads the pasted link and says what it is', async () => {
    await type(input('name="count"'), '5');
    const stream = await load(playlistLink);

    const sent = new URL(stream.url, location.href).searchParams;
    expect(stream.url).toContain('/Search/url/stream?');
    expect(sent.get('url')).toBe(playlistLink);
    expect(sent.get('count')).toBe('5');

    stream.event('link', { kind: 'playlist', id: 'PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si' });
    stream.send(first);
    await draw();

    expect(text('footer .link')).toBe('Playlist PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si');
    expect(text('footer .status')).toBe('Received 1 video(s)...');
    expect(titles()).toEqual(['First video']);

    const next = await load(channelLink);
    expect(stream.closed).toBeTrue();
    expect(titles()).toEqual([]);
    expect(text('footer .link')).toBe('');

    next.event('link', { kind: 'channel', id: 'UCSJ4gkVC6NrvII8umztf0Ow', phrase: 'christmas' });
    await draw();
    expect(text('footer .link')).toBe('Channel UCSJ4gkVC6NrvII8umztf0Ow, search "christmas"');
  });

  it('names the channel tab of the link', async () => {
    const stream = await load('https://www.youtube.com/@lofigirl/shorts');

    stream.event('link', { kind: 'channel', id: '@lofigirl', tab: 'shorts' });
    await draw();
    expect(text('footer .link')).toBe('Channel @lofigirl, Shorts');

    stream.event('link', { kind: 'channel', id: '@lofigirl', tab: 'streams' });
    await draw();
    expect(text('footer .link')).toBe('Channel @lofigirl, Live');
  });

  it('shows why a link was rejected', async () => {
    const stream = await load('https://example.com/x');

    stream.fail({ kind: 'rejected', message: 'This is not a YouTube link.' });
    await draw();

    expect(text('footer .status')).toBe('Link rejected: This is not a YouTube link.');
  });

  it('opens the video of a video link', async () => {
    const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
    const stream = await load('https://youtu.be/dQw4w9WgXcQ');

    stream.event('link', { kind: 'video', id: 'dQw4w9WgXcQ' });
    await draw();

    expect(navigate).toHaveBeenCalledOnceWith(['/manifest', 'dQw4w9WgXcQ']);
    expect(stream.closed).toBeTrue();
  });

  it('does not reopen the video on return', async () => {
    const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
    const listing = await load(playlistLink);
    listing.send(first);
    const link = 'https://youtu.be/dQw4w9WgXcQ';
    const stream = await load(link);
    stream.event('link', { kind: 'video', id: 'dQw4w9WgXcQ' });

    await leaveAndComeBack();

    expect(input('name="url"').value).toBe(link);
    expect(titles()).toEqual([]);
    expect(text('footer .status')).toBe('Opened video dQw4w9WgXcQ.');
    expect(navigate).toHaveBeenCalledTimes(1);
    expect(streams.length).toBe(2);
  });

  it('does not jump to the video when the page was left before the answer', async () => {
    const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
    const stream = await load('https://youtu.be/dQw4w9WgXcQ');
    fixture.componentInstance.open = false;
    await draw();

    stream.event('link', { kind: 'video', id: 'dQw4w9WgXcQ' });
    fixture.componentInstance.open = true;
    await draw();

    expect(navigate).not.toHaveBeenCalled();
    expect(stream.closed).toBeTrue();
    expect(text('footer .status')).toBe('Video dQw4w9WgXcQ not opened: press Load to open it.');
  });

  it('runs on while the page is away', async () => {
    const stream = await load(playlistLink);
    fixture.componentInstance.open = false;
    await draw();
    expect(stream.closed).toBeFalse();

    stream.send(first);
    fixture.componentInstance.open = true;
    await draw();

    expect(titles()).toEqual(['First video']);
    expect(text('footer .status')).toBe('Received 1 video(s)...');
  });

  it('keeps the link and its results when the page is left and opened again', async () => {
    const stream = await load(playlistLink);
    stream.event('link', { kind: 'search', query: 'lofi girl' });
    stream.send(first);
    stream.send(second);
    stream.done(JSON.stringify({ playlistCount: null }));
    await draw();

    await leaveAndComeBack();

    expect(input('name="url"').value).toBe(playlistLink);
    expect(titles()).toEqual(['First video', 'Second video']);
    expect(text('footer .link')).toBe('Search "lofi girl"');
    expect(text('footer .status')).toBe('Done. Received 2 video(s).');
  });
});
