import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RouterModule } from '@angular/router';
import { ScrollingModule } from '@angular/cdk/scrolling';
import { MatButtonModule } from '@angular/material/button';
import { VideoResult } from '../service/reelnest-api.service';
import { VideoList } from './video-list';
import { VideoListComponent } from './video-list.component';

describe('VideoListComponent', () => {
  let fixture: ComponentFixture<VideoListComponent>;
  let list: VideoList;

  const few: VideoResult = { id: 'a1', title: 'Few views', viewCount: 10 };
  const many: VideoResult = { id: 'b2', title: 'Many views', viewCount: 1000 };
  const some: VideoResult = { id: 'c3', title: 'Some views', viewCount: 100 };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RouterModule.forRoot([]), ScrollingModule, MatButtonModule],
      declarations: [VideoListComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(VideoListComponent);
    list = new VideoList();
    fixture.componentRef.setInput('list', list);
    // Virtual scroll draws rows only inside a viewport that has a size.
    const host: HTMLElement = fixture.nativeElement;
    host.style.display = 'flex';
    host.style.height = '600px';
    fixture.detectChanges();
  });

  async function draw() {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }

  function rows(): HTMLElement[] {
    return Array.from(fixture.nativeElement.querySelectorAll('.list .row'));
  }

  function titles(): string[] {
    return rows().map(row => row.querySelector('.title a')!.textContent!.trim());
  }

  function header(label: string): HTMLButtonElement {
    const buttons: HTMLButtonElement[] = Array.from(fixture.nativeElement.querySelectorAll('.row.header button'));
    return buttons.find(button => button.textContent!.trim().startsWith(label))!;
  }

  it('shows nothing when empty', async () => {
    await draw();

    expect(fixture.nativeElement.querySelector('.row.header')).toBeNull();
    expect(rows().length).toBe(0);
  });

  it('shows rows in arrival order, each title linking to its format picker', async () => {
    list.add(few);
    list.add(many);
    list.add(some);
    await draw();

    expect(titles()).toEqual(['Few views', 'Many views', 'Some views']);
    expect(rows().map(row => row.querySelector('.number')!.textContent!.trim())).toEqual(['1', '2', '3']);
    expect(rows().map(row => row.querySelector('.title a')!.getAttribute('href')))
      .toEqual(['/manifest/a1', '/manifest/b2', '/manifest/c3']);
  });

  it('cycles a header through descending, ascending and arrival order', async () => {
    list.add(few);
    list.add(many);
    list.add(some);
    await draw();

    header('Views').click();
    await draw();
    expect(titles()).toEqual(['Many views', 'Some views', 'Few views']);
    expect(header('Views').textContent).toContain('▼');
    expect(list.sortKey).toBe('views');

    header('Views').click();
    await draw();
    expect(titles()).toEqual(['Few views', 'Some views', 'Many views']);
    expect(header('Views').textContent).toContain('▲');

    header('Views').click();
    await draw();
    expect(titles()).toEqual(['Few views', 'Many views', 'Some views']);
    expect(header('Views').textContent!.trim()).toBe('Views');
  });

  it('keeps the sort when videos are added and when the list is cleared', async () => {
    list.add(few);
    list.add(many);
    list.add(some);
    await draw();
    header('Views').click();
    await draw();

    list.add({ id: 'd4', title: 'Between', viewCount: 500 });
    await draw();
    expect(titles()).toEqual(['Many views', 'Between', 'Some views', 'Few views']);

    list.clear();
    list.add(few);
    list.add({ id: 'e5', title: 'Newest', viewCount: 50 });
    await draw();
    expect(titles()).toEqual(['Newest', 'Few views']);
    expect(header('Views').textContent).toContain('▼');
  });
});
