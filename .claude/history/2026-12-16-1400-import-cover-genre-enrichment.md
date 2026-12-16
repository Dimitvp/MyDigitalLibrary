# Imports always look up a cover and genres

**Date:** 2026-12-16
**Context:** Books added after the first big import never got a genre or a
cover, because both had only ever been filled in by one-off manual backfills
(see `2026-09-13-1742-wishlist-full-crud-cover-search-backfill.md` and
`2026-09-14-1114-wishlist-freeform-edit-language-genre-backfill.md`). The CSV
import set neither, and the ISBN/link import page always sent `genreNames: null`.
**Status:** On branch `claude/project-thread-uxb516`, PR open for review. Not
deployed yet.

## What changed

A new `Application/Import/Enrichment` step that every import path runs:

- **`IImportEnrichmentStep` / `ImportEnrichmentStep`** — fills in only what
  is missing: genres when the work has none, a cover when the edition has none
  and no cover download is already queued. Covers go through the existing
  `ICoverDownloadQueue`, so saving a book still never waits on a download.
- **`IBookEnrichmentService` / `BookEnrichmentService`** — ISBN lookup first;
  title/author search as the fallback, accepted only if `TitleSimilarity`
  says the titles really match (and never taking an ISBN from it).
- **`IGenreClassifier` / `CatalogGenreClassifier` + `GenreKeywordMatcher`** —
  maps provider categories (Google Books "History", "Computers", …) onto the
  catalog's **existing** genres via `GenreKeywordMap.Default`. It never
  creates a genre, so the three Bulgarian buckets stay the only ones.
- **`TitleSimilarity`** — the title-match guard, moved out of
  `WishlistService` so both callers share it.

Wired into:

- `CsvImportService` — every row, new or matched by ISBN.
- `LibraryItemService.CreateAsync` (composite create) — covers the import
  page and the scripted imports that go through `POST /library-items`.
- `ImportLookupService` now returns `SuggestedGenreNames`; the import page
  sends them as the work's genres.

## Audiobooks

An audiobook's ISBN is not the print ISBN and a print cover is not the
audiobook cover, so for audiobooks there is no ISBN lookup and no cover.
Genres still come from a title match, since genre belongs to the work. The
import page now also drops the looked-up ISBN, cover and page count when the
format is switched to Audiobook (before, that combination was rejected by
`Edition.SetIsbn`).

## Not covered

- `POST /wishlist` (manual add) is not enriched: a bare wish has no edition to
  hang a cover on. The existing "find missing covers" action still covers it.
- Open Library returns no categories, so genres only come from Google Books
  and depend on its anonymous quota. When nothing matches, the book is left
  without a genre rather than guessed.

## Tests

- Unit: `TitleSimilarityTests`, `GenreKeywordMatcherTests`,
  `BookEnrichmentServiceTests`, `ImportEnrichmentStepTests`, plus a new
  `ImportLookupServiceTests` case.
- Integration: `ApiWebApplicationFactory` swaps in `StubBookEnrichmentService`
  so tests never call the real providers; new
  `CsvImportEndpointsTests.Imported_books_get_their_genres_from_the_enrichment_step`.
