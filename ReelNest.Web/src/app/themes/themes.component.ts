import { Component, OnDestroy, OnInit, ViewChild, computed, inject } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { MatDialog } from '@angular/material/dialog';
import { Observable, finalize } from 'rxjs';
import { BottomBar } from '../bottom-bar';
import { refusal } from '../refusal';
import { ColourTheme, ReelNestApiService } from '../service/reelnest-api.service';
import { ConfirmUserChangeDialogComponent, UserChangeQuestion } from '../users/confirm-user-change-dialog.component';
import { ColourThemes } from './colour-themes';

/**
 * `/themes`: the install's colour themes, for an admin in every mode (UI-5, R79); the list is the API's,
 * read again after every answer, and shared with the top bar's theme menu.
 */
@Component({
  selector: 'app-themes',
  standalone: false,
  templateUrl: './themes.component.html',
  styleUrl: './themes.component.css'
})
export class ThemesComponent implements OnInit, OnDestroy {
  /** The theme count, shown in the bottom bar. */
  @ViewChild(CdkPortal, { static: true }) private bottomBarContent!: CdkPortal;

  private readonly bottomBar = inject(BottomBar);
  private readonly api = inject(ReelNestApiService);
  private readonly dialog = inject(MatDialog);
  readonly colourThemes = inject(ColourThemes);

  readonly statusMessage = computed(() => {
    const themes = this.colourThemes.themes();
    if (this.colourThemes.failed()) {
      return 'Could not load the themes.';
    }
    if (!themes) {
      return 'Loading themes...';
    }
    return themes.length === 1 ? '1 theme' : `${themes.length} themes`;
  });

  /** The own theme as typed (R76); kept when the API refuses it. */
  newTheme = emptyNewTheme();
  adding = false;
  /** Why the API refused the last own theme. */
  addError: string | null = null;
  /** Why the last change failed. */
  actionError: string | null = null;

  canAdd(): boolean {
    return !!this.newTheme.name.trim() && !this.adding;
  }

  /** Sends the new theme, the name trimmed; the API checks it (R76), the list is read again either way. */
  add(): void {
    if (!this.canAdd()) {
      return;
    }

    const typed = { ...this.newTheme };
    const name = typed.name.trim();
    this.adding = true;
    this.addError = null;
    this.api.addTheme(name, typed.primary, typed.tertiary).pipe(finalize(() => {
      this.adding = false;
      this.colourThemes.reload();
    })).subscribe({
      next: () => {
        // A form changed while the request was in flight is the next theme, not this one.
        if (this.newTheme.name === typed.name && this.newTheme.primary === typed.primary && this.newTheme.tertiary === typed.tertiary) {
          this.newTheme = emptyNewTheme();
        }
      },
      error: error => this.addError = refusal(error, `Could not add ${name}.`),
    });
  }

  setEnabled(theme: ColourTheme, enabled: boolean): void {
    this.change(theme, this.api.setThemeEnabled(theme.id, enabled));
  }

  makeDefault(theme: ColourTheme): void {
    this.change(theme, this.api.setDefaultTheme(theme.id));
  }

  /** Asks first, then deletes the own theme. */
  delete(theme: ColourTheme): void {
    const question: UserChangeQuestion = {
      title: 'Delete theme?',
      name: theme.name,
      hint: 'Browsers that picked it show the default theme instead.',
      action: 'Delete',
    };
    this.dialog.open(ConfirmUserChangeDialogComponent, { data: question, width: '420px' })
      .afterClosed()
      .subscribe(confirmed => {
        if (confirmed) {
          this.change(theme, this.api.deleteTheme(theme.id));
        }
      });
  }

  /** Sends one change; the list is read again either way, and a refusal shows above the list. */
  private change(theme: ColourTheme, call: Observable<void>): void {
    this.actionError = null;
    call.pipe(finalize(() => this.colourThemes.reload())).subscribe({
      error: error => this.actionError = error?.status === 404
        ? 'This theme no longer exists.'
        : refusal(error, `Could not change ${theme.name}.`),
    });
  }

  ngOnInit(): void {
    this.bottomBar.show(this.bottomBarContent);
    this.colourThemes.reload();
  }

  ngOnDestroy(): void {
    this.bottomBar.clear(this.bottomBarContent);
  }
}

function emptyNewTheme() {
  return { name: '', primary: '#2e7d32', tertiary: '#8d6e63' };
}
