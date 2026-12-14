import { Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';

/** What a confirmation asks: the title, the user's name, what follows, and the button's label. */
export interface UserChangeQuestion {
  title: string;
  name: string;
  hint: string;
  action: string;
}

/** Asks before Disable or Remove admin (R66); closes with true only on the action's button. */
@Component({
  selector: 'app-confirm-user-change-dialog',
  standalone: false,
  templateUrl: './confirm-user-change-dialog.component.html',
  styleUrl: '../downloads-list/confirm-delete-dialog.component.css'
})
export class ConfirmUserChangeDialogComponent {
  readonly question = inject<UserChangeQuestion>(MAT_DIALOG_DATA);
}
