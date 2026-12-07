import { Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { UtubeApiService } from '../service/utube.service';

/** Plays one library item from the download volume. */
@Component({
  selector: 'app-video-display',
  templateUrl: './video-display.component.html',
  styleUrls: ['./video-display.component.css'],
  standalone: false
})
export class VideoDisplayComponent implements OnInit {

  mediaUrl: string | null = null;
  mediaPath: string | null = null;
  /** The file name, without its folders. */
  mediaName: string | null = null;
  isVideo = true;
  error: string | null = null;

  constructor(
    private route: ActivatedRoute,
    private utubeService: UtubeApiService) { }

  ngOnInit(): void {
    this.route.queryParamMap.subscribe(params => {
      this.loadMedia(params.get('path'));
    });
  }

  loadMedia(path: string | null): void {
    this.error = null;
    this.mediaUrl = null;
    this.mediaPath = path;
    this.mediaName = path ? path.split(/[\\/]/).pop() ?? path : null;

    if (!path) {
      return;
    }

    this.isVideo = !this.isAudioFile(path);
    this.mediaUrl = this.utubeService.getStreamUrl(path);
  }

  onMediaError(event: Event): void {
    this.error = 'Failed to load the file.';
    console.error('Media error:', event);
  }

  private isAudioFile(path: string): boolean {
    const lowerPath = path.toLowerCase();
    return lowerPath.endsWith('.mp3') || lowerPath.endsWith('.wav') || lowerPath.endsWith('.m4a');
  }
}
