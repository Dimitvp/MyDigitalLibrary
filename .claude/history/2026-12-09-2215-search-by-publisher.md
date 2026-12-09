# Search by publisher in "Библиотека" and "Искам я"

**Date:** 2026-12-09
**Context:** The owner wanted the search box on both list pages to also find
books by publisher (e.g. "бард" → everything published by Бард).
**Status:** On branch `feat/search-by-publisher`, PR open for review. Not
deployed yet.

## What changed

- **Library (server-side search):** `LibraryItemService.ListAsync` now also
  matches `q` against `Edition.Publisher`, with the same case-insensitive
  start-of-word regex already used for title/author (`TextSearch.WordPrefixPattern`).
- **Wishlist (client-side search):** `WishlistEntryDto` gained `Publisher`,
  taken from the preferred edition via `EditionDisplayInfo.Publisher`
  (populated in `BookCatalogService.GetEditionDisplayInfoAsync`). The
  substring match was extracted from `wishlist-list.page.ts` into
  `features/wishlist/wishlist-search.ts` (`matchesWishlistSearch`) so it can be
  unit-tested, and now includes the publisher.
- Search placeholders (bg/en) mention the publisher.

## Files changed

- `src/MyDigitalLibrary.Application/Catalog/BookCatalogService.cs`
- `src/MyDigitalLibrary.Application/LibraryItems/LibraryItemService.cs`
- `src/MyDigitalLibrary.Application/Wishlist/WishlistEntryDto.cs`
- `tests/MyDigitalLibrary.Api.IntegrationTests/LibraryItems/LibraryItemEndpointsTests.cs` (1 new test)
- `tests/MyDigitalLibrary.Api.IntegrationTests/Wishlist/WishlistEndpointsTests.cs` (publisher assertion)
- `src/web/src/app/core/api/models.ts`
- `src/web/src/app/features/wishlist/wishlist-search.ts` + `.spec.ts` (new)
- `src/web/src/app/features/wishlist/wishlist-list/wishlist-list.page.ts`
- `src/web/public/assets/i18n/bg.json`, `en.json`

## Notes

- No migration: `Edition.Publisher` already exists.
- Wishlist entries with no preferred edition have no publisher, so they can't
  match on it (same as cover/language today).
