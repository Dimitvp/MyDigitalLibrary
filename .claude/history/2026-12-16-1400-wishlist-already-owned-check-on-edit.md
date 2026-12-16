# Wishlist already-owned check also runs on edit, extracted and unit-tested

**Date:** 2026-12-16
**Context:** Follow-up to the open items in
`2026-09-14-1305-wishlist-duplicate-guard-edition-persist-detail-page.md`:
the already-owned check only ran when adding a wish, not when editing one
later, and the rule itself had no unit tests. The other open items in the
older wishlist entries were either done since (fulfill flow, editable
format, integration tests for the add-time check) or are data fixes that
need the owner.
**Status:** Complete on branch `claude/project-thread-u2j4f6`, PR open.
Build clean, all unit tests (Application 30, Domain 94) and integration
tests (142) pass. Not deployed.

## What changed

- The matching rule moved out of `WishlistService` into a pure static
  `AlreadyOwnedPolicy.FindConflict(WishedBook, OwnedCopy[])` (same style as
  `MetadataMergePolicy`). Behaviour is unchanged: exact ISBN match always
  conflicts; a title match conflicts only with the same format and a
  language that isn't known to differ.
- The database part (load the user's shelf, excluding Sold/GivenAway, and
  throw `wishlist_entry.already_owned` 409) is `WishlistOwnershipGuard`,
  registered as scoped in `Program.cs` and injected into `WishlistService`.
- `WishlistService.UpdateAsync` now runs the guard when the desired format
  or the preferred edition changes. This covers changing the format on the
  edit page and linking an edition after the fact (`linkEdition`, used by
  cover upload and the edition section). The check uses the work's title
  and the linked edition's ISBN/language.
- Edits that keep format and edition (priority, note, price, out of stock)
  are deliberately not re-checked, so a wish for something bought later
  can still be edited.

## Files changed

- `src/MyDigitalLibrary.Application/Wishlist/AlreadyOwnedPolicy.cs` (new)
- `src/MyDigitalLibrary.Application/Wishlist/WishlistOwnershipGuard.cs` (new)
- `src/MyDigitalLibrary.Application/Wishlist/WishlistService.cs`
- `src/MyDigitalLibrary.Api/Program.cs`
- `tests/MyDigitalLibrary.Application.Tests/Wishlist/AlreadyOwnedPolicyTests.cs` (new, 12 cases)
- `tests/MyDigitalLibrary.Api.IntegrationTests/Wishlist/WishlistEndpointsTests.cs` (3 new update tests)

## What's still open

- Renaming the work (`PUT /works/{id}`) or changing an existing edition's
  ISBN/language (`PUT /editions/{id}`) from the wishlist edit page still
  isn't checked: those endpoints are shared with the library and know
  nothing about wishes. A new ISBN that matches an owned edition is still
  stopped by the catalog-wide `edition.duplicate` check.
- No frontend change was needed: the global error interceptor already
  shows the `wishlist_entry.already_owned` message for PUT as well.

## Next

Nothing queued. Owner to review and merge the PR.
