import { ProfileDefaults } from '../service/reelnest-api.service';
import { savedAudioStreams, savedVideoStreams } from '../testing/saved-formats';
import { preselect } from './format-defaults';

/** R84, on the formats of the saved manifest (`testing/saved-formats.ts`). */
describe('preselect', () => {
  const defaults = (fields: Partial<ProfileDefaults>): ProfileDefaults =>
    ({ downloadKind: null, maxHeight: null, container: null, ...fields });

  it('selects nothing without a download kind', () => {
    const none = { videoFormatId: null, audioFormatId: null };

    expect(preselect(savedVideoStreams, savedAudioStreams, undefined)).toEqual(none);
    expect(preselect(savedVideoStreams, savedAudioStreams, defaults({ maxHeight: 720, container: 'mp4' }))).toEqual(none);
  });

  it('merge picks the best mp4 video up to the height and an m4a audio, not a -drc copy', () => {
    expect(preselect(savedVideoStreams, savedAudioStreams, defaults({ downloadKind: 'merge', maxHeight: 720, container: 'mp4' })))
      .toEqual({ videoFormatId: '136', audioFormatId: '140' });
  });

  it('audio picks only an audio, video only a video', () => {
    expect(preselect(savedVideoStreams, savedAudioStreams, defaults({ downloadKind: 'audio', container: 'webm' })))
      .toEqual({ videoFormatId: null, audioFormatId: '251' });
    expect(preselect(savedVideoStreams, savedAudioStreams, defaults({ downloadKind: 'video' })))
      .toEqual({ videoFormatId: '137', audioFormatId: null });
  });

  it('falls back to another container, then to the smallest height above the maximum', () => {
    const noWebmVideo = savedVideoStreams.filter(video => video.ext !== 'webm');
    expect(preselect(noWebmVideo, savedAudioStreams, defaults({ downloadKind: 'merge', maxHeight: 480, container: 'webm' })))
      .toEqual({ videoFormatId: '135', audioFormatId: '140' });

    const from240p = savedVideoStreams.filter(video => video.height! >= 240);
    expect(preselect(from240p, savedAudioStreams, defaults({ downloadKind: 'video', maxHeight: 144 })))
      .toEqual({ videoFormatId: '133', audioFormatId: null });
  });

  it('takes a -drc copy only when nothing else is left', () => {
    const drcOnly = savedAudioStreams.filter(audio => audio.formatId.endsWith('-drc'));

    expect(preselect([], drcOnly, defaults({ downloadKind: 'audio', container: 'mp4' })))
      .toEqual({ videoFormatId: null, audioFormatId: '140-drc' });
  });

  it("prefers YouTube's default language track", () => {
    const dubbed = savedAudioStreams.map(audio => audio.formatId === '250' ? { ...audio, isAudioLanguageDefault: 'True' } : audio);

    expect(preselect([], dubbed, defaults({ downloadKind: 'audio' })).audioFormatId).toBe('250');
  });
});
