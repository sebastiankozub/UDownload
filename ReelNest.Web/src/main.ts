import { platformBrowserDynamic } from '@angular/platform-browser-dynamic';
import { AppModule } from './app/app.module';
import { applySavedColours } from './app/theme';

// The colour theme shown last, before Angular renders anything: no flash of Azure, and the sign-in page shows it too (R80).
applySavedColours(localStorage, document.documentElement.style);

platformBrowserDynamic().bootstrapModule(AppModule, {
  ngZoneEventCoalescing: true,
})
  .catch(err => console.error(err));
