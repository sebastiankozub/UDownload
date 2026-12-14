import { StreamImportRequest } from '../service/reelnest-api.service';

export type FormatKind = 'audio' | 'video';

/**
 * The selection on the format picker: at most one audio and one video format (R1).
 * Picking a format replaces the earlier one of its kind; picking it again clears it.
 */
export class FormatSelection {
  private readonly selected: Record<FormatKind, string | null> = { audio: null, video: null };

  get audioFormatId(): string | null {
    return this.selected.audio;
  }

  get videoFormatId(): string | null {
    return this.selected.video;
  }

  get canQueue(): boolean {
    return this.selected.audio !== null || this.selected.video !== null;
  }

  pick(kind: FormatKind, formatId: string): void {
    this.selected[kind] = this.selected[kind] === formatId ? null : formatId;
  }

  isSelected(kind: FormatKind, formatId: string): boolean {
    return this.selected[kind] === formatId;
  }

  request(videoId: string): StreamImportRequest | null {
    if (!videoId || !this.canQueue) {
      return null;
    }

    return {
      videoId,
      audioFormatIds: this.selected.audio ? [this.selected.audio] : [],
      videoFormatIds: this.selected.video ? [this.selected.video] : [],
    };
  }
}
