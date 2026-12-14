import { TestBed } from '@angular/core/testing';
import { RouterModule } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { HomeComponent } from './home.component';

describe('HomeComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RouterModule.forRoot([]), MatButtonModule],
      declarations: [HomeComponent],
    }).compileComponents();
  });

  // INFRA-4 example 9.
  it('shows the app name', () => {
    const fixture = TestBed.createComponent(HomeComponent);
    fixture.detectChanges();
    const page: HTMLElement = fixture.nativeElement;

    expect(page.querySelector('h1')?.textContent?.trim()).toBe('ReelNest');
    expect(page.textContent).not.toContain('UDownload');
  });
});
