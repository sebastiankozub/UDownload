import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { PortalModule } from '@angular/cdk/portal';
import { ScrollingModule } from '@angular/cdk/scrolling';
import { NoopAnimationsModule } from '@angular/platform-browser/animations';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { BottomBar } from '../bottom-bar';
import { SearchFailure, VideoResult } from '../service/utube.service';
import { VideoListComponent } from '../video-list/video-list.component';
import { VideoSearchComponent } from './video-search.component';
import { EVENT_SOURCE } from './video-search-session';

/** The page and the bottom bar, as `AppComponent` shows them; `open` false is like being on another page. */
@Component({
  template: `
    <app-video-search *ngIf="open" />
    <footer><ng-template [cdkPortalOutlet]="bottomBar.content()" /></footer>`,
  standalone: false
})
class HostComponent {
  open = true;
  constructor(readonly bottomBar: BottomBar) {}
}

/** Stands in for the search stream; the spec plays the server. */
class FakeStream {
  onmessage: ((event: MessageEvent) => void) | null = null;
  onerror: (() => void) | null = null;
  closed = false;
  private listeners: Record<string, (event: MessageEvent) => void> = {};

  constructor(readonly url: string) {}

  addEventListener(type: string, listener: (event: MessageEvent) => void) {
    this.listeners[type] = listener;
  }

  close() {
    this.closed = true;
  }

  send(video: VideoResult) {
    this.onmessage!(new MessageEvent('message', { data: JSON.stringify(video) }));
  }

  done() {
    this.listeners['done'](new MessageEvent('done'));
  }

  fail(failure: SearchFailure) {
    this.listeners['failed'](new MessageEvent('failed', { data: JSON.stringify(failure) }));
  }
}

describe('VideoSearchComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  let streams: FakeStream[];

  const few: VideoResult = { id: 'a1', title: 'Few views', viewCount: 10 };
  const many: VideoResult = { id: 'b2', title: 'Many views', viewCount: 1000 };
  const some: VideoResult = { id: 'c3', title: 'Some views', viewCount: 100 };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        FormsModule, RouterModule.forRoot([]), PortalModule, ScrollingModule, NoopAnimationsModule,
        MatButtonModule, MatCheckboxModule, MatExpansionModule, MatFormFieldModule, MatInputModule, MatSelectModule,
      ],
      declarations: [HostComponent, VideoSearchComponent, VideoListComponent],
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

  /** Leaves the page and opens it again, as the router does. */
  async function leaveAndComeBack() {
    fixture.componentInstance.open = false;
    await draw();
    fixture.componentInstance.open = true;
    await draw();
  }

  function input(name: string): HTMLInputElement {
    return fixture.nativeElement.querySelector(`app-video-search input[${name}]`);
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

  function status(): string {
    return text('footer .status');
  }

  /** Starts a search and returns its stream. */
  async function search(): Promise<FakeStream> {
    button('Search').click();
    await draw();
    return streams[streams.length - 1];
  }

  it('keeps the query when the page is left and opened again', async () => {
    await type(input('name="query"'), 'lofi');
    await type(input('name="count"'), '50');
    await type(input('name="minViews"'), '1000');
    await type(input('name="titleFilter"'), 'remix');

    await leaveAndComeBack();

    expect(input('name="query"').value).toBe('lofi');
    expect(input('name="count"').value).toBe('50');
    expect(input('name="minViews"').value).toBe('1000');
    expect(input('name="titleFilter"').value).toBe('remix');
    expect(text('mat-panel-description')).toBe('≥ 1,000 views · title remix');
  });

  it('keeps results, sort order and status when the page is left and opened again', async () => {
    const stream = await search();
    stream.send(few);
    stream.send(many);
    stream.send(some);
    stream.done();
    await draw();
    button('Views').click();
    await draw();

    await leaveAndComeBack();

    expect(titles()).toEqual(['Many views', 'Some views', 'Few views']);
    expect(button('Views').textContent).toContain('▼');
    expect(status()).toBe('Done. Received 3 result(s).');
  });

  it('runs on while the page is away', async () => {
    const stream = await search();
    fixture.componentInstance.open = false;
    await draw();
    expect(stream.closed).toBeFalse();

    stream.send(few);
    stream.send(many);
    stream.done();
    fixture.componentInstance.open = true;
    await draw();

    expect(titles()).toEqual(['Few views', 'Many views']);
    expect(status()).toBe('Done. Received 2 result(s).');
    expect(stream.closed).toBeTrue();
    expect(streams.length).toBe(1);
  });

  it('stops a search after coming back to it', async () => {
    const stream = await search();
    stream.send(few);
    await leaveAndComeBack();

    button('Stop').click();
    await draw();

    expect(stream.closed).toBeTrue();
    expect(status()).toBe('Stopped after 1 result(s).');
    expect(button('Stop').disabled).toBeTrue();
  });

  it('shows a failure that came while the page was away', async () => {
    const stream = await search();
    fixture.componentInstance.open = false;
    await draw();

    stream.fail({ kind: 'cookies', message: 'YouTube asks to sign in.' });
    fixture.componentInstance.open = true;
    await draw();

    expect(status()).toBe('Search failed: YouTube asks to sign in.');
    expect(button('Search').disabled).toBeFalse();
  });
});
