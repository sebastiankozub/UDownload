import { DownloadedFileItem, FolderSize } from '../service/reelnest-api.service';
import { groupByVideo, LibraryGroup } from './library-groups';

const item = (path: string, sizeBytes = 1): DownloadedFileItem => ({
  name: path.split('/').pop()!, path, sizeBytes, modifiedAtUtc: '2026-12-01T10:00:00Z',
  contentType: 'video/mp4', isPlayable: true, folderKind: '',
});

const summary = (groups: LibraryGroup[]) =>
  groups.map(group => ({ name: group.name, files: group.files.map(file => file.name), sizeBytes: group.sizeBytes }));

describe('groupByVideo', () => {
  const b1 = item('b/merge/720p-22/b1.mp4');
  const a1 = item('a/video/720p-247/a1.webm');
  const top = item('top.mp3', 12);
  const b2 = item('b/audio/medium-140/b2.m4a');
  const sizes: FolderSize[] = [{ name: 'a', sizeBytes: 500 }, { name: 'b', sizeBytes: 900 }];

  it('groups in the order of their first file, Other files last', () => {
    const shown = [b1, a1, top, b2];

    expect(summary(groupByVideo(shown, shown, sizes))).toEqual([
      { name: 'b', files: ['b1.mp4', 'b2.m4a'], sizeBytes: 900 },
      { name: 'a', files: ['a1.webm'], sizeBytes: 500 },
      { name: null, files: ['top.mp3'], sizeBytes: 12 },
    ]);
  });

  it('filters hide groups but not folder sizes', () => {
    const c1 = item('c/audio/medium-140/c1.m4a');
    const all = [b1, a1, top, b2, c1];

    expect(summary(groupByVideo([b2, c1], all, sizes))).toEqual([
      { name: 'b', files: ['b2.m4a'], sizeBytes: 900 },
      { name: 'c', files: ['c1.m4a'], sizeBytes: null },
    ]);
  });
});
