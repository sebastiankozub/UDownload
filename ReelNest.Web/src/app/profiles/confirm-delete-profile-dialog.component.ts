import { Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Profile } from '../service/reelnest-api.service';

/** Asks before a profile is deleted (R48); closes with true only on Delete. */
@Component({
  selector: 'app-confirm-delete-profile-dialog',
  standalone: false,
  templateUrl: './confirm-delete-profile-dialog.component.html',
  styleUrl: '../downloads-list/confirm-delete-dialog.component.css'
})
export class ConfirmDeleteProfileDialogComponent {
  readonly profile = inject<Profile>(MAT_DIALOG_DATA);
}
