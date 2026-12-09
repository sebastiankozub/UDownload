/** Plain formatters shared by the pages; `-` stands for an unknown or zero value. */

export function formatDuration(seconds?: number | null): string {
  if (!seconds || seconds <= 0) {
    return '-';
  }

  const hours = Math.floor(seconds / 3600);
  const minutes = Math.floor((seconds % 3600) / 60);
  const remainingSeconds = seconds % 60;
  const twoDigits = (value: number) => value.toString().padStart(2, '0');

  return hours > 0
    ? `${hours}:${twoDigits(minutes)}:${twoDigits(remainingSeconds)}`
    : `${minutes}:${twoDigits(remainingSeconds)}`;
}

/** Without a locale, the browser's own. */
export function formatViews(viewCount?: number | null, locale?: string): string {
  if (!viewCount || viewCount <= 0) {
    return '-';
  }

  return viewCount.toLocaleString(locale);
}

export function formatFileSize(sizeBytes?: number | null): string {
  if (!sizeBytes || sizeBytes <= 0) {
    return '-';
  }

  const units = ['B', 'KB', 'MB', 'GB', 'TB'];
  let size = sizeBytes;
  let unitIndex = 0;

  while (size >= 1024 && unitIndex < units.length - 1) {
    size /= 1024;
    unitIndex++;
  }

  return `${size.toFixed(size >= 10 || unitIndex === 0 ? 0 : 1)} ${units[unitIndex]}`;
}

/** The first character of a name, upper-cased; a whole emoji, not half of it, and one character even for `ß`. */
export function initial(name: string): string {
  return [...(([...name.trim()][0] ?? '').toUpperCase())][0] ?? '';
}
