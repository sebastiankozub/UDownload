import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { AppConfig } from '../app-config';
import { SortDirection, SortKey } from '../video-list/search-sort';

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

/** The current user as `Account/me` answers; `mode` is the auth mode (`none`, `local` or `oidc`). */
export interface Me {
  id: string;
  name: string;
  admin: boolean;
  mode: string;
}

/** One of the current user's profiles as `api/Profiles` answers; `current` marks the one in use (R47). */
export interface Profile {
  id: string;
  name: string;
  current: boolean;
  /** The profile theme; null (or missing) follows the default theme (R80). */
  themeId?: string | null;
  /** The profile defaults (R83); missing on an older API. */
  defaults?: ProfileDefaults | null;
  /** The search defaults (R85); missing on an older API. */
  searchDefaults?: SearchDefaults | null;
  /** How Downloaded files are grouped (R92); missing on an older API. */
  libraryGrouping?: LibraryGrouping | null;
}

/** A profile's library grouping (FILE-9): `byVideo` groups Downloaded files by video folder (R93). */
export interface LibraryGrouping {
  byVideo: boolean;
}

/** A top-level folder of the downloads folder (a video folder) and the bytes of every file below it (R93). */
export interface FolderSize {
  name: string;
  sizeBytes: number;
}

/** What a profile's search pages start with (USER-10); a null field is unset, no features is none. */
export interface SearchDefaults {
  uploaded: string | null;
  length: string | null;
  features: string[];
  order: string | null;
  sort: SortKey | null;
  sortDirection: SortDirection | null;
}

/** What a profile's format picker starts with (USER-6); a null field is unset. */
export interface ProfileDefaults {
  downloadKind: DownloadKind | null;
  maxHeight: number | null;
  container: PreferredContainer | null;
}

/** The words of the folder kind (R37): one audio, one video, or one of each merged. */
export type DownloadKind = 'audio' | 'video' | 'merge';

/** Matched on a format's `ext` (R84). */
export type PreferredContainer = 'mp4' | 'webm';

/** The heights a profile may stop at (R83). */
export const maxHeights = [144, 240, 360, 480, 720, 1080, 1440, 2160] as const;

/** `LOCAL_SIGNUP`, as `Account/signup` answers it (R67). */
export interface SignUpSetting {
  signUp: 'off' | 'approval' | 'open';
}

/** A sign-up's answer: enabled at once (`open`) or waiting for an admin (`approval`, R68). */
export interface SignedUp {
  enabled: boolean;
}

/**
 * One of the family's users as `api/Users` answers (`local` mode, admins only, R56); `owner` marks the owner (R61),
 * `waiting` a sign-up waiting for an admin's approval, not enabled (R69).
 */
export interface AppUser {
  id: string;
  name: string;
  email: string;
  role: UserRole;
  enabled: boolean;
  owner: boolean;
  waiting: boolean;
}

export type UserRole = 'admin' | 'user';

/**
 * A colour theme as `api/Themes` answers (R76): two seed colours `#rrggbb` the browser builds the dark and light
 * variants from; `default` marks the default theme (R78), which is always enabled (R77).
 */
export interface ColourTheme {
  id: string;
  name: string;
  primary: string;
  tertiary: string;
  builtIn: boolean;
  enabled: boolean;
  default: boolean;
}

/** A new user as `POST api/Users` takes it (R57). */
export interface NewUser {
  name: string;
  email: string;
  password: string;
  role: UserRole;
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

/** One playlist of a playlist search, as `Search/stream?type=playlist` sends it. */
export interface PlaylistResult {
  id: string;
  title: string;
  channel?: string;
  channelUrl?: string;
  thumbnail?: string;
  webpageUrl?: string;
}

/** One channel of a channel search, as `Search/stream?type=channel` sends it. */
export interface ChannelResult {
  id: string;
  /** The channel's name. */
  title: string;
  /** `@name`; missing for "- Topic" channels. */
  handle?: string;
  followers?: number | null;
  verified?: boolean;
  description?: string;
  /** The smallest avatar. */
  thumbnail?: string;
  webpageUrl?: string;
}

/** Data of the `link` event of `Search/url/stream`: what a pasted link points to. */
export interface PastedLink {
  kind: 'search' | 'playlist' | 'channel' | 'video';
  query?: string | null;
  sp?: string | null;
  id?: string | null;
  phrase?: string | null;
  tab?: 'shorts' | 'streams' | null;
}

/** Data of the `done` event of `Search/playlist/stream`. */
export interface PlaylistDone {
  playlistCount?: number | null;
}

/** The filesystem holding the downloads folder. */
export interface DiskSpace {
  totalBytes: number;
  freeBytes: number;
}

/** How many empty folders a clean removed (R39). */
export interface EmptyFoldersRemoved {
  removed: number;
}

export interface DownloadedFileItem {
  name: string;
  path: string;
  sizeBytes: number;
  modifiedAtUtc: string;
  contentType: string;
  isPlayable: boolean;
  /** `audio`, `video` or `merge`; empty outside a kind folder (R37). */
  folderKind: string;
}

/** Answer of `DELETE Downloads/queued` (FILE-8, R98): how many waiting jobs were dropped. */
export interface DownloadQueueCleared {
  dropped: number;
}

/**
 * A download job and its progress (FILE-12, R95, R96): size, speed and ETA as `yt-dlp` prints them;
 * `file` is 1, or 2 for the audio of a merge, 0 before the first progress line.
 */
export interface DownloadJob {
  id: string;
  videoId: string;
  videoFormatId: string | null;
  audioFormatId: string | null;
  state: 'queued' | 'running' | 'finished' | 'failed';
  file: number;
  percent: number | null;
  size: string | null;
  speed: string | null;
  eta: string | null;
  error: string | null;
}

@Injectable({
  providedIn: 'root'
})
export class ReelNestApiService {

  constructor(private http: HttpClient, private config: AppConfig) { }

  /** The API address from the frontend config (R22). */
  private get baseUrl(): string {
    return this.config.apiUrl;
  }

  postDownload(request: StreamImportRequest): Observable<any> {
    return this.http.post<any>(`${this.baseUrl}/StreamStorage/Import`, request);
  }

  getDownloadedFiles(): Observable<DownloadedFileItem[]> {
    return this.http.get<DownloadedFileItem[]>(`${this.baseUrl}/StreamStorage/files`);
  }

  /** Who the API sees: in `none` mode always the Owner. */
  getMe(): Observable<Me> {
    return this.http.get<Me>(`${this.baseUrl}/Account/me`);
  }

  /** Signs in to `local` mode: 204 and the session cookie; 403 for a disabled account with the right password (R70), otherwise 401 (R53). */
  signIn(email: string, password: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/Account/signin`, { email, password });
  }

  /** Who may sign up in `local` mode (R67, R71); 404 in other modes. */
  getSignUp(): Observable<SignUpSetting> {
    return this.http.get<SignUpSetting>(`${this.baseUrl}/Account/signup`);
  }

  /** Signs up to `local` mode (R68): 201 with whether the account is enabled now; enabled also sets the session cookie. */
  signUp(name: string, email: string, password: string): Observable<SignedUp> {
    return this.http.post<SignedUp>(`${this.baseUrl}/Account/signup`, { name, email, password });
  }

  /** Signs out of `local` mode: the API removes the session cookie (R55). */
  signOut(): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/Account/signout`, {});
  }

  /** The current user's profiles, oldest first; a user without profiles gets `Default` (R45). */
  getProfiles(): Observable<Profile[]> {
    return this.http.get<Profile[]>(`${this.baseUrl}/Profiles`);
  }

  /** Every theme, built-ins first, the default marked (R76-R78); every user may read them. */
  getThemes(): Observable<ColourTheme[]> {
    return this.http.get<ColourTheme[]>(`${this.baseUrl}/Themes`);
  }

  /** Adds an own theme (admins, R76, R79): 400 for a name or colour refused, 409 for a taken name. */
  addTheme(name: string, primary: string, tertiary: string): Observable<ColourTheme> {
    return this.http.post<ColourTheme>(`${this.baseUrl}/Themes`, { name, primary, tertiary });
  }

  /** 409 for a built-in or the default theme (R76, R77). */
  deleteTheme(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/Themes/${encodeURIComponent(id)}`);
  }

  /** 409 when disabling the default theme (R77). */
  setThemeEnabled(id: string, enabled: boolean): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/Themes/${encodeURIComponent(id)}/enabled`, { enabled });
  }

  /** The default for everyone, winning over `DEFAULT_THEME` (R78); 409 for a disabled theme (R77). */
  setDefaultTheme(id: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/Themes/default`, { id });
  }

  /** Makes this profile the browser's current one: the API answers with the profile cookie (R47, R50). */
  switchProfile(id: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/Profiles/current`, { id });
  }

  /** Sets a profile's theme; null follows the default (R81). */
  setProfileTheme(id: string, themeId: string | null): Observable<Profile> {
    return this.http.put<Profile>(`${this.baseUrl}/Profiles/${encodeURIComponent(id)}/theme`, { themeId });
  }

  /** Stores a profile's search defaults; all null and no features clears them (R85). */
  setProfileSearchDefaults(id: string, defaults: SearchDefaults): Observable<Profile> {
    return this.http.put<Profile>(`${this.baseUrl}/Profiles/${encodeURIComponent(id)}/search-defaults`, defaults);
  }

  /** Stores a profile's library grouping (R92). */
  setProfileLibraryGrouping(id: string, grouping: LibraryGrouping): Observable<Profile> {
    return this.http.put<Profile>(`${this.baseUrl}/Profiles/${encodeURIComponent(id)}/library-grouping`, grouping);
  }

  /** Stores a profile's download defaults; all null clears them (R83). */
  setProfileDefaults(id: string, defaults: ProfileDefaults): Observable<Profile> {
    return this.http.put<Profile>(`${this.baseUrl}/Profiles/${encodeURIComponent(id)}/defaults`, defaults);
  }

  addProfile(name: string): Observable<Profile> {
    return this.http.post<Profile>(`${this.baseUrl}/Profiles`, { name });
  }

  renameProfile(id: string, name: string): Observable<Profile> {
    return this.http.put<Profile>(`${this.baseUrl}/Profiles/${encodeURIComponent(id)}`, { name });
  }

  deleteProfile(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/Profiles/${encodeURIComponent(id)}`);
  }

  /** The family's users, sorted by name (R56). */
  getUsers(): Observable<AppUser[]> {
    return this.http.get<AppUser[]>(`${this.baseUrl}/Users`);
  }

  createUser(user: NewUser): Observable<AppUser> {
    return this.http.post<AppUser>(`${this.baseUrl}/Users`, user);
  }

  /** Disabling ends the user's sessions (R58). */
  setUserEnabled(id: string, enabled: boolean): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/Users/${encodeURIComponent(id)}/enabled`, { enabled });
  }

  /** Applies from the user's next request (R60). */
  setUserRole(id: string, role: UserRole): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/Users/${encodeURIComponent(id)}/role`, { role });
  }

  /** Ends the user's sessions and clears a lockout (R59). */
  resetUserPassword(id: string, password: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/Users/${encodeURIComponent(id)}/password`, { password });
  }

  getDiskSpace(): Observable<DiskSpace> {
    return this.http.get<DiskSpace>(`${this.baseUrl}/StreamStorage/space`);
  }

  /** Each video folder with the size of every file below it, by name (R93). */
  getFolderSizes(): Observable<FolderSize[]> {
    return this.http.get<FolderSize[]>(`${this.baseUrl}/StreamStorage/folders`);
  }

  deleteDownloadedFile(path: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/StreamStorage/files?path=${encodeURIComponent(path)}`);
  }

  removeEmptyFolders(): Observable<EmptyFoldersRemoved> {
    return this.http.delete<EmptyFoldersRemoved>(`${this.baseUrl}/StreamStorage/empty-folders`);
  }

  fetchManifest(videoId: string): Observable<any> {
    return this.http.get(`${this.baseUrl}/Search/fetchmanifest/${encodeURIComponent(videoId)}`);
  }

  /** The download jobs, in queue order (R95). */
  getDownloads(): Observable<DownloadJob[]> {
    return this.http.get<DownloadJob[]>(`${this.baseUrl}/Downloads`);
  }

  /** Admin only: drops every waiting download; the running one finishes (R98). */
  clearDownloadQueue(): Observable<DownloadQueueCleared> {
    return this.http.delete<DownloadQueueCleared>(`${this.baseUrl}/Downloads/queued`);
  }

  /** The download jobs now and every later change, then `done` once none is queued or running (R95, R96). */
  getDownloadsStreamUrl(): string {
    return `${this.baseUrl}/Downloads/stream`;
  }

  getStreamUrl(path: string): string {
    return `${this.baseUrl}/StreamStorage/stream?path=${encodeURIComponent(path)}`;
  }

  getSearchStreamUrl(query: string, count: number, filter: SearchFilter & SourceFilter & { type?: 'video' | 'playlist' | 'channel' } = {}): string {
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

  /** A search for playlists only; it takes a title filter and nothing else (R16). */
  getPlaylistSearchStreamUrl(query: string, count: number, title = ''): string {
    return this.getSearchStreamUrl(query, count, { type: 'playlist', title });
  }

  /** The videos of one playlist; only the id is sent, never a URL (R15). */
  getPlaylistVideosStreamUrl(playlistId: string, count: number): string {
    const params = new URLSearchParams({ id: playlistId, count: count.toString() });
    return `${this.baseUrl}/Search/playlist/stream?${params.toString()}`;
  }

  /** A search for channels only; it takes a title filter and nothing else (R16). */
  getChannelSearchStreamUrl(query: string, count: number, title = ''): string {
    return this.getSearchStreamUrl(query, count, { type: 'channel', title });
  }

  /**
   * The videos tab of one channel, or its channel search when a phrase is given (a blank one is not sent, R18);
   * only the id is sent, never a URL or handle (R17).
   */
  getChannelVideosStreamUrl(channelId: string, count: number, phrase = ''): string {
    const params = new URLSearchParams({ id: channelId, count: count.toString() });
    if (phrase.trim()) {
      params.set('q', phrase.trim());
    }
    return `${this.baseUrl}/Search/channel/stream?${params.toString()}`;
  }

  /** The videos a pasted link points to; the server takes the link apart and checks it (R19). */
  getPastedUrlStreamUrl(link: string, count: number): string {
    const params = new URLSearchParams({ url: link, count: count.toString() });
    return `${this.baseUrl}/Search/url/stream?${params.toString()}`;
  }
}

// POST
//  /api/StreamStorage/Import
