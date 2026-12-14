import { PreferredContainer, ProfileDefaults } from '../service/reelnest-api.service';
import { AudioStream, AvStream, VideoStream } from './file-quality-picker.component';

/** The formats the picker selects when formats load (R84); null where nothing is preselected. */
export interface Preselection {
  videoFormatId: string | null;
  audioFormatId: string | null;
}

/** The audio `ext` that goes with a video container: an `mp4` video with an `m4a` audio. */
const audioExtFor: Record<PreferredContainer, string> = { mp4: 'm4a', webm: 'webm' };

/** Picks formats from the profile defaults (R84); without a download kind nothing is preselected. */
export function preselect(videos: VideoStream[], audios: AudioStream[], defaults: ProfileDefaults | null | undefined): Preselection {
  const kind = defaults?.downloadKind ?? null;
  const video = kind === 'video' || kind === 'merge' ? pickVideo(videos, defaults!) : null;
  const audio = kind === 'audio' || kind === 'merge' ? pickAudio(audios, defaults!, video) : null;
  return { videoFormatId: video?.formatId ?? null, audioFormatId: audio?.formatId ?? null };
}

/**
 * The highest height up to the maximum (none there: the smallest above it);
 * at that height the preferred container when there is one, then the highest bitrate.
 */
function pickVideo(videos: VideoStream[], defaults: ProfileDefaults): VideoStream | null {
  const known = videos.filter(video => video.height != null);
  const allowed = known.filter(video => defaults.maxHeight === null || video.height! <= defaults.maxHeight);
  const height = allowed.length > 0
    ? Math.max(...allowed.map(video => video.height!))
    : Math.min(...known.map(video => video.height!));
  const atHeight = known.filter(video => video.height === height);
  return highestBitrate(prefer(atHeight, video => video.ext === defaults.container));
}

/**
 * The audio of YouTube's default language track when one is marked, not a `-drc` copy while another is left,
 * in the `ext` that goes with the video's container (or the preferred one); then the highest bitrate.
 */
function pickAudio(audios: AudioStream[], defaults: ProfileDefaults, video: VideoStream | null): AudioStream | null {
  const container = (video?.ext ?? defaults.container) as PreferredContainer | null;
  const wantedExt = container ? audioExtFor[container] : null;
  const inLanguage = prefer(audios, audio => String(audio.isAudioLanguageDefault).toLowerCase() === 'true');
  const plain = prefer(inLanguage, audio => !audio.formatId.endsWith('-drc'));
  return highestBitrate(prefer(plain, audio => audio.ext === wantedExt));
}

/** The streams that match, or all of them when none does. */
function prefer<T>(streams: T[], matches: (stream: T) => boolean): T[] {
  const matching = streams.filter(matches);
  return matching.length > 0 ? matching : streams;
}

function highestBitrate<T extends AvStream>(streams: T[]): T | null {
  return streams.reduce<T | null>((best, stream) => best === null || (stream.bitrateKbps ?? -1) > (best.bitrateKbps ?? -1) ? stream : best, null);
}
