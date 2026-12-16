import { Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';

/** Asks before the waiting downloads are dropped (R98); closes with true only on Drop. */
@Component({
  selector: 'app-confirm-clear-queue-dialog',
  standalone: false,
  templateUrl: './confirm-clear-queue-dialog.component.html',
})
export class ConfirmClearQueueDialogComponent {
  /** How many downloads wait. */
  readonly waiting = inject<number>(MAT_DIALOG_DATA);
}
