import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface StreamImportRequest {
  videoId: string;
  audioFormatIds: string[];
  videoFormatIds: string[];
}

/** Source filter and source order of a search, applied by YouTube; empty means any. */
export interface SourceFilter {
  uploaded?: string;
  length?: string;
  /** Comma-separated. */
  features?: string;
  order?: string;
}

/** Local filter of a search; durations in seconds. */
export interface SearchFilter {
  minDuration?: number;
  maxDuration?: number;
  minViews?: number;
  title?: string;
}

/** Why a search ended early, as the `failed` event of `Search/stream` sends it. */
export interface SearchFailure {
  kind: 'cookies' | 'outdated' | 'timeout' | 'rejected' | 'failed';
  message: string;
}

/** One video of a search, as `Search/stream` sends it. */
export interface VideoResult {
  id: string;
  title: string;
  duration?: number;
  uploader?: string;
  channel?: string;
  viewCount?: number;
  webpageUrl?: string;
  thumbnail?: string;
  uploadDate?: string;
  dateIsApproximate?: boolean;
  liveStatus?: 'live' | 'upcoming' | 'was_live';
  channelUrl?: string;
  channelVerified?: boolean;
  description?: string;
}

export interface DownloadedFileItem {
  name: string;
  path: string;
  sizeBytes: number;
  modifiedAtUtc: string;
  contentType: string;
  isPlayable: boolean;
}

@Injectable({
  providedIn: 'root'
})
export class UtubeApiService {

  private baseUrl: string = 'https://localhost:7101/api';

  constructor(private http: HttpClient) { }

  getData(endpoint: string): Observable<any> {
    return this.http.get(`${this.baseUrl}/${endpoint}`);
  }

  postDownload(request: StreamImportRequest): Observable<any> {
    return this.http.post<any>(`${this.baseUrl}/StreamStorage/Import`, request);
  }

  getDownloadedFiles(): Observable<DownloadedFileItem[]> {
    return this.http.get<DownloadedFileItem[]>(`${this.baseUrl}/StreamStorage/files`);
  }

  fetchManifest(videoId: string): Observable<any> {
    return this.http.get(`${this.baseUrl}/Search/fetchmanifest/${encodeURIComponent(videoId)}`);
  }

  getStreamUrl(path: string): string {
    return `${this.baseUrl}/StreamStorage/stream?path=${encodeURIComponent(path)}`;
  }

  getSearchStreamUrl(query: string, count: number, filter: SearchFilter & SourceFilter = {}): string {
    const params = new URLSearchParams({
      q: query,
      count: count.toString(),
    });

    for (const [name, value] of Object.entries(filter)) {
      if (value !== undefined && value !== null && value !== '') {
        params.set(name, String(value));
      }
    }

    return `${this.baseUrl}/Search/stream?${params.toString()}`;
  }
}

// POST
//  /api/StreamStorage/Import
