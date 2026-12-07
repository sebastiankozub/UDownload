import { Component } from '@angular/core';
import { BottomBar } from './bottom-bar';
import { Theme, startTheme, switchTheme, themeStorageKey } from './theme';

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  standalone: false,
  styleUrl: './app.component.css'
})
export class AppComponent {
  theme: Theme = startTheme(
    localStorage.getItem(themeStorageKey),
    window.matchMedia('(prefers-color-scheme: dark)').matches);

  constructor(readonly bottomBar: BottomBar) {
    this.applyTheme();
  }

  switchTheme() {
    this.theme = switchTheme(this.theme, localStorage);
    this.applyTheme();
  }

  private applyTheme() {
    document.documentElement.style.colorScheme = this.theme;
  }
}
