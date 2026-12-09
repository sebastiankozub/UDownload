import { Component } from '@angular/core';

/** Asks before the empty folders are removed (R39); closes with true only on Remove. */
@Component({
  selector: 'app-confirm-remove-empty-folders-dialog',
  standalone: false,
  templateUrl: './confirm-remove-empty-folders-dialog.component.html',
  styleUrl: './confirm-remove-empty-folders-dialog.component.css'
})
export class ConfirmRemoveEmptyFoldersDialogComponent { }
