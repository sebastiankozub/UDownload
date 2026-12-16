import { DownloadedFileItem, FolderSize } from '../service/reelnest-api.service';

/** A video folder of Downloaded files and its shown files (R93); `name` null is "Other files". */
export interface LibraryGroup {
  name: string | null;
  files: DownloadedFileItem[];
  /** The whole folder's size; null when the API gave none. */
  sizeBytes: number | null;
}

/** The top-level folder of a file under the downloads folder; null for a file directly in it. */
export function videoFolder(file: DownloadedFileItem): string | null {
  const slash = file.path.indexOf('/');
  return slash > 0 ? file.path.slice(0, slash) : null;
}

/**
 * The shown files grouped by video folder (R93): groups in the order of their first shown file, "Other files" last,
 * each file in the shown order. A folder's size is the API's whole-folder size, whatever the filters show;
 * "Other files" is sized by every listed file directly in the downloads folder.
 */
export function groupByVideo(shown: readonly DownloadedFileItem[], all: readonly DownloadedFileItem[], sizes: readonly FolderSize[]): LibraryGroup[] {
  const sizeOf = new Map(sizes.map(size => [size.name, size.sizeBytes]));
  const groups = new Map<string, LibraryGroup>();
  const others: DownloadedFileItem[] = [];

  for (const file of shown) {
    const name = videoFolder(file);
    if (name === null) {
      others.push(file);
      continue;
    }

    let group = groups.get(name);
    if (!group) {
      group = { name, files: [], sizeBytes: sizeOf.get(name) ?? null };
      groups.set(name, group);
    }
    group.files.push(file);
  }

  const result = [...groups.values()];
  if (others.length > 0) {
    const sizeBytes = all.filter(file => videoFolder(file) === null).reduce((sum, file) => sum + file.sizeBytes, 0);
    result.push({ name: null, files: others, sizeBytes });
  }
  return result;
}
