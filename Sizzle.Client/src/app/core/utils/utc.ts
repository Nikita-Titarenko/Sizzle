import { PageResponse } from '../models';

/**
 * The API reads some timestamps back from MySQL without a zone (`2026-12-02T16:46:48.627166`),
 * which the browser would take for local time. They are all UTC, so mark them as such.
 */
export function asUtc<T extends string | null | undefined>(value: T): T {
  return (
    typeof value === 'string' && /T\d{2}:\d{2}(:\d{2}(\.\d+)?)?$/.test(value) ? `${value}Z` : value
  ) as T;
}

/** Copies `item` with the named timestamp fields marked as UTC. */
export function withUtc<T extends object>(item: T, fields: (keyof T)[]): T {
  const copy = { ...item };
  for (const field of fields) {
    copy[field] = asUtc(copy[field] as string | null) as T[keyof T];
  }
  return copy;
}

export function mapPage<T>(page: PageResponse<T>, fix: (item: T) => T): PageResponse<T> {
  return { ...page, data: page.data.map(fix) };
}
