import { Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { formatFileSize } from '../formatting';
import { DownloadedFileItem } from '../service/reelnest-api.service';

/** Asks before a library item is deleted; closes with true only on Delete. */
@Component({
  selector: 'app-confirm-delete-dialog',
  standalone: false,
  templateUrl: './confirm-delete-dialog.component.html',
  styleUrl: './confirm-delete-dialog.component.css'
})
export class ConfirmDeleteDialogComponent {
  readonly file = inject<DownloadedFileItem>(MAT_DIALOG_DATA);
  readonly size = formatFileSize(this.file.sizeBytes);
}
