import type { WishlistEntry } from '../../core/api/models';

/**
 * Client-side free-text match for the wishlist ("Искам я") — the whole list is
 * already loaded, so filtering happens in the browser. Matches a substring of
 * the title, any author or the publisher. `query` is expected trimmed and
 * lower-cased by the caller (done once per keystroke, not once per entry).
 * The publisher comes from the entry's preferred edition, so entries without
 * one simply can't match on it.
 */
export function matchesWishlistSearch(entry: WishlistEntry, query: string): boolean {
  if (!query) return true;
  const haystack = [entry.workTitle, ...entry.authorNames, entry.publisher ?? ''].join(' ').toLowerCase();
  return haystack.includes(query);
}
