# Wishlist already-owned guard now also runs on edit, wish-scoped edition save, first unit tests for the rule

**Date:** 2026-12-16
**Context:** Follow-up to the open items of
`2026-09-14-1305-wishlist-duplicate-guard-edition-persist-detail-page.md`
and `2026-09-14-1114-wishlist-freeform-edit-language-genre-backfill.md`.
Of their "What's still open" lists, two were code changes: (1) the
already-owned check only ran when a wish was *created*, never when it was
edited later, and (2) the rule had no automated tests. The rest (the 7
uncategorized titles, the possible *Cunk* duplicate, the three-bucket genre
taxonomy) are data/owner decisions and were left alone.
**Status:** Complete. `dotnet build` clean; all .NET tests pass (Application
37, Domain 94, API integration 143 against a Testcontainers Postgres);
Angular `ng test` (8) and `ng build --configuration development` clean.
Not clicked through in a browser this time — behavior is covered by the
new integration tests against the real API host.
**Commits:** this branch, one PR.

## What we built

### 1. The already-owned rule, extracted and unit-tested

The check that used to be a private method inside `WishlistService` is now
three small pieces in `Application/Wishlist/Ownership/`:

- `WishCandidate` / `OwnedCopy` — records describing "the book I want"
  (title, format, ISBN, language) and "a copy I still have".
- `AlreadyOwnedPolicy` — the pure rule, no EF: ISBN match always conflicts
  (ISBN-10 and ISBN-13 of the same book now match, invalid ISBNs are
  ignored); a title match conflicts only on the same format and a language
  that is equal or unknown on either side. Same behavior as before, plus
  `IdentityChanged(before, after)` for the edit path.
- `AlreadyOwnedGuard` (scoped, DI) — loads the user's owned copies (still
  excluding Sold/GivenAway), applies the policy, throws the existing
  `wishlist_entry.already_owned` 409. Also `DescribeAsync` builds a
  candidate from a work + format + edition id.

`AlreadyOwnedPolicyTests` (19 cases) covers every branch of the rule.

### 2. Re-check on edit, but only when the edit changes what the wish points at

`WishlistService.UpdateAsync` describes the wish before and after the
edit and calls `EnsureChangeNotOwnedAsync`, which only runs the check if
format, ISBN, language (or title) actually changed. A priority/note/price
edit, or linking a blank edition for a cover upload, never gets blocked —
so wishes saved before the guard existed, or for a book bought after it was
wished for, stay editable.

### 3. Wish-scoped edition save: `PUT /api/v1/wishlist/{id}/edition`

The edit page's "Издание" section used to save through the generic
`PUT /api/v1/editions/{id}`, which knows nothing about wishes, so changing
a wish's ISBN/language there skipped the check entirely. New
`WishlistEditionService.SaveEditionAsync` (own class, SRP) re-checks with
the new ISBN/language, then updates the existing edition via
`EditionService.UpdateAsync` or, for a bare wish, creates one via
`BookCatalogService.CreateEditionAsync` and links it in one
`SaveChangesAsync`. On a conflict nothing is written.

Frontend: `WishlistApiService.saveEdition()` calls the new endpoint;
`wishlist-edit.page.ts` `saveEdition()` is now one request instead of the
client-side create-edition-then-link chain. The 409 shows through the
existing global error interceptor and translation key; no new strings.

## Why we built it this way

**Only re-check when identity changes.** Blocking every edit of a wish
that already collides with an owned copy would lock the owner out of
editing old wishes. Comparing normalized before/after candidates keeps the
guard strict for real changes and silent for everything else.

**Pure policy + thin guard.** The rule is the part worth testing exhaustively;
keeping it EF-free means plain unit tests, while the integration tests
prove the wiring (endpoint, DI, DB query).

## Files created/changed

- `src/MyDigitalLibrary.Application/Wishlist/Ownership/{WishCandidate,OwnedCopy,AlreadyOwnedPolicy,AlreadyOwnedGuard}.cs` (new)
- `src/MyDigitalLibrary.Application/Wishlist/WishlistEditionService.cs` (new)
- `src/MyDigitalLibrary.Application/Wishlist/WishlistService.cs` — uses the guard on create and update; old private check removed.
- `src/MyDigitalLibrary.Api/Endpoints/WishlistEndpoints.cs` — `PUT /{id}/edition`.
- `src/MyDigitalLibrary.Api/Program.cs` — registers `AlreadyOwnedGuard`, `WishlistEditionService`.
- `tests/MyDigitalLibrary.Application.Tests/Wishlist/AlreadyOwnedPolicyTests.cs` (new)
- `tests/MyDigitalLibrary.Api.IntegrationTests/Wishlist/WishlistEndpointsTests.cs` — 4 new tests (format switch blocked, priority-only edit allowed, edition save on bare wish, edition save blocked by language).
- `src/web/src/app/features/wishlist/wishlist-api.service.ts` / `.spec.ts` (spec new)
- `src/web/src/app/features/wishlist/wishlist-edit/wishlist-edit.page.ts`

## What's still open

- Renaming a work's title (`PUT /api/v1/works/{id}`) doesn't re-run the
  check: works are shared between library and wishlist, so a title fix is
  a catalog edit, not a wish edit.
- Data items from the 2026-09-14 files are unchanged: 7 wishes without a
  genre, the two *The World According to Cunk* entries, the three-genre
  taxonomy. Those are for the owner.

## Next

Nothing queued. Waiting on review of the PR.
