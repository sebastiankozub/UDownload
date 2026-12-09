import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AppModule } from './app.module';
import { ProfilesComponent } from './profiles/profiles.component';
import { SignInComponent } from './sign-in/sign-in.component';
import { VideoSearchComponent } from './video-search/video-search.component';

describe('AppRoutingModule', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [AppModule] }).compileComponents();
  });

  it('shows the video search page at /video-search', async () => {
    const harness = await RouterTestingHarness.create();

    const page = await harness.navigateByUrl('/video-search');

    expect(page).toBeInstanceOf(VideoSearchComponent);
  });

  it('redirects /search to /video-search', async () => {
    const harness = await RouterTestingHarness.create();

    const page = await harness.navigateByUrl('/search');

    expect(TestBed.inject(Router).url).toBe('/video-search');
    expect(page).toBeInstanceOf(VideoSearchComponent);
  });

  it('shows the profiles page at /profiles', async () => {
    const harness = await RouterTestingHarness.create();

    const page = await harness.navigateByUrl('/profiles');

    expect(page).toBeInstanceOf(ProfilesComponent);
  });

  it('shows the sign-in page at /sign-in', async () => {
    const harness = await RouterTestingHarness.create();

    const page = await harness.navigateByUrl('/sign-in?returnUrl=%2Fdownloads');

    expect(page).toBeInstanceOf(SignInComponent);
  });
});
