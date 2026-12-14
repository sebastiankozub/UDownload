import { Injectable, effect, inject, untracked } from '@angular/core';
import { ChannelSearchSession } from '../channel-search/channel-search-session';
import { PlaylistSearchSession } from '../playlist-search/playlist-search-session';
import { ProfileList } from '../profiles/profile-list';
import { SearchDefaults } from '../service/reelnest-api.service';
import { firstDirection } from '../video-list/search-sort';
import { VideoSearchSession } from './video-search-session';

const none: SearchDefaults = { uploaded: null, length: null, features: [], order: null, sort: null, sortDirection: null };

/**
 * Puts the current profile's search defaults on the search pages (R86): when the profile is first known,
 * when another becomes current, and when its search defaults change. Otherwise hand changes stay;
 * a running search goes on, its list is sorted again.
 */
@Injectable({ providedIn: 'root' })
export class SearchDefaultsOnPages {
  private readonly video = inject(VideoSearchSession);
  private readonly playlist = inject(PlaylistSearchSession);
  private readonly channel = inject(ChannelSearchSession);
  /** The profile and defaults put on the pages last, so a list read again with the same ones changes nothing. */
  private applied?: string;

  constructor() {
    const profiles = inject(ProfileList);
    effect(() => {
      const current = profiles.current();
      if (!current) {
        return;
      }

      // Missing on an older API: no defaults.
      const defaults = { ...none, ...current.searchDefaults };
      const key = JSON.stringify([current.id, defaults]);
      if (key !== this.applied) {
        this.applied = key;
        untracked(() => this.apply(defaults));
      }
    });
  }

  private apply(defaults: SearchDefaults): void {
    const sort = defaults.sort === 'relevance' ? null : defaults.sort;
    this.video.uploaded = defaults.uploaded ?? '';
    this.video.length = defaults.length ?? '';
    this.video.order = defaults.order ?? '';
    for (const feature of this.video.features) {
      feature.selected = defaults.features.includes(feature.value);
    }

    for (const list of [this.video.videoList, this.playlist.videoList, this.channel.videoList]) {
      list.sortTo(sort ?? 'relevance', sort ? defaults.sortDirection ?? firstDirection(sort) : 'asc');
    }
  }
}
