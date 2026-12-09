import type { WishlistEntry } from '../../core/api/models';
import { matchesWishlistSearch } from './wishlist-search';

function entry(overrides: Partial<WishlistEntry> = {}): WishlistEntry {
  return {
    id: '1',
    userId: 'u',
    workId: 'w',
    preferredEditionId: null,
    desiredFormat: 'Physical',
    priority: 3,
    maxPrice: null,
    note: null,
    addedOn: '2026-01-01',
    isFulfilled: false,
    isOutOfStock: false,
    workTitle: 'Дюн',
    authorNames: ['Франк Хърбърт'],
    coverImageUrl: null,
    language: null,
    genreNames: [],
    coverType: null,
    publisher: null,
    ...overrides,
  };
}

describe('matchesWishlistSearch', () => {
  it('matches everything for an empty query', () => {
    expect(matchesWishlistSearch(entry(), '')).toBe(true);
  });

  it('matches by title and by author', () => {
    expect(matchesWishlistSearch(entry(), 'дюн')).toBe(true);
    expect(matchesWishlistSearch(entry(), 'хърбърт')).toBe(true);
  });

  it('matches by publisher, case-insensitively', () => {
    expect(matchesWishlistSearch(entry({ publisher: 'Бард' }), 'бард')).toBe(true);
  });

  it('does not match an unrelated publisher or an entry without one', () => {
    expect(matchesWishlistSearch(entry({ publisher: 'Колибри' }), 'бард')).toBe(false);
    expect(matchesWishlistSearch(entry(), 'бард')).toBe(false);
  });
});
