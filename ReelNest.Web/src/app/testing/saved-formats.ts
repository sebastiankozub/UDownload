import { AudioStream, VideoStream } from '../file-quality-picker/file-quality-picker.component';

/**
 * The audio-only and video-only formats `fetchmanifest` gives for the saved manifest
 * `ReelNest.Api.Tests/Fixtures/manifest-formats-full.json` (USER-6), with the fields the preselection reads (R84).
 */
function audio(fields: Pick<AudioStream, 'formatId' | 'ext' | 'container' | 'audioCodec' | 'bitrateKbps' | 'isAudioLanguageDefault'>): AudioStream {
  return { url: '', size: '', bitrate: '', hashId: fields.formatId, ...fields };
}

function video(fields: Pick<VideoStream, 'formatId' | 'ext' | 'container' | 'videoCodec' | 'height' | 'bitrateKbps'>): VideoStream {
  return { url: '', size: '', bitrate: '', hashId: fields.formatId, videoQuality: `${fields.height}p`, videoResolution: '', ...fields };
}

export const savedAudioStreams: AudioStream[] = [
  audio({ formatId: "249-drc", ext: "webm", container: "webm_dash", audioCodec: "opus", bitrateKbps: 55.703, isAudioLanguageDefault: "False" }),
  audio({ formatId: "250-drc", ext: "webm", container: "webm_dash", audioCodec: "opus", bitrateKbps: 71.273, isAudioLanguageDefault: "False" }),
  audio({ formatId: "249", ext: "webm", container: "webm_dash", audioCodec: "opus", bitrateKbps: 54.076, isAudioLanguageDefault: "False" }),
  audio({ formatId: "250", ext: "webm", container: "webm_dash", audioCodec: "opus", bitrateKbps: 71.069, isAudioLanguageDefault: "False" }),
  audio({ formatId: "140-drc", ext: "m4a", container: "m4a_dash", audioCodec: "mp4a.40.2", bitrateKbps: 129.568, isAudioLanguageDefault: "False" }),
  audio({ formatId: "251-drc", ext: "webm", container: "webm_dash", audioCodec: "opus", bitrateKbps: 139.772, isAudioLanguageDefault: "False" }),
  audio({ formatId: "140", ext: "m4a", container: "m4a_dash", audioCodec: "mp4a.40.2", bitrateKbps: 129.561, isAudioLanguageDefault: "False" }),
  audio({ formatId: "251", ext: "webm", container: "webm_dash", audioCodec: "opus", bitrateKbps: 140.086, isAudioLanguageDefault: "False" }),
];

export const savedVideoStreams: VideoStream[] = [
  video({ formatId: "160", ext: "mp4", container: "mp4_dash", videoCodec: "avc1.4D400C", height: 144, bitrateKbps: 29.103 }),
  video({ formatId: "278", ext: "webm", container: "webm_dash", videoCodec: "vp9", height: 144, bitrateKbps: 26.323 }),
  video({ formatId: "394", ext: "mp4", container: "mp4_dash", videoCodec: "av01.0.00M.08", height: 144, bitrateKbps: 21.034 }),
  video({ formatId: "133", ext: "mp4", container: "mp4_dash", videoCodec: "avc1.4D4015", height: 240, bitrateKbps: 59.459 }),
  video({ formatId: "242", ext: "webm", container: "webm_dash", videoCodec: "vp9", height: 240, bitrateKbps: 41.753 }),
  video({ formatId: "395", ext: "mp4", container: "mp4_dash", videoCodec: "av01.0.00M.08", height: 240, bitrateKbps: 33.192 }),
  video({ formatId: "134", ext: "mp4", container: "mp4_dash", videoCodec: "avc1.4D401E", height: 360, bitrateKbps: 109.289 }),
  video({ formatId: "243", ext: "webm", container: "webm_dash", videoCodec: "vp9", height: 360, bitrateKbps: 83.125 }),
  video({ formatId: "396", ext: "mp4", container: "mp4_dash", videoCodec: "av01.0.01M.08", height: 360, bitrateKbps: 61.584 }),
  video({ formatId: "135", ext: "mp4", container: "mp4_dash", videoCodec: "avc1.4D401F", height: 480, bitrateKbps: 192.485 }),
  video({ formatId: "244", ext: "webm", container: "webm_dash", videoCodec: "vp9", height: 480, bitrateKbps: 141.181 }),
  video({ formatId: "397", ext: "mp4", container: "mp4_dash", videoCodec: "av01.0.04M.08", height: 480, bitrateKbps: 103.145 }),
  video({ formatId: "136", ext: "mp4", container: "mp4_dash", videoCodec: "avc1.64001F", height: 720, bitrateKbps: 386.961 }),
  video({ formatId: "247", ext: "webm", container: "webm_dash", videoCodec: "vp9", height: 720, bitrateKbps: 326.422 }),
  video({ formatId: "398", ext: "mp4", container: "mp4_dash", videoCodec: "av01.0.05M.08", height: 720, bitrateKbps: 201.356 }),
  video({ formatId: "137", ext: "mp4", container: "mp4_dash", videoCodec: "avc1.640028", height: 1080, bitrateKbps: 790.958 }),
  video({ formatId: "248", ext: "webm", container: "webm_dash", videoCodec: "vp9", height: 1080, bitrateKbps: 563.325 }),
  video({ formatId: "399", ext: "mp4", container: "mp4_dash", videoCodec: "av01.0.08M.08", height: 1080, bitrateKbps: 394.167 }),
];
