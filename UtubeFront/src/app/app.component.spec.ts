import { TestBed } from '@angular/core/testing';
import { RouterModule } from '@angular/router';
import { PortalModule } from '@angular/cdk/portal';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { AppComponent } from './app.component';

describe('AppComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RouterModule.forRoot([]), PortalModule, MatToolbarModule, MatButtonModule],
      declarations: [AppComponent],
    }).compileComponents();
  });

  it('shows the page between a top bar and a bottom bar', () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    const shell: HTMLElement = fixture.nativeElement;

    const topBar = shell.querySelector('.top-bar')!;
    expect(topBar.textContent).toContain('UDownload');
    expect(Array.from(topBar.querySelectorAll('a'), a => a.textContent?.trim()))
      .toEqual(['Home', 'Video search', 'Playlist search', 'Channel search', 'Paste URL', 'Formats', 'Downloaded files', 'Player']);
    expect(topBar.querySelectorAll('a')[1].getAttribute('href')).toBe('/video-search');
    expect(topBar.querySelector('button.theme-switch')).not.toBeNull();

    const parts = Array.from(shell.querySelectorAll('.top-bar, main router-outlet, .bottom-bar'));
    expect(parts.map(part => part.className.split(' ')[0] || part.tagName.toLowerCase()))
      .toEqual(['top-bar', 'router-outlet', 'bottom-bar']);
  });
});
