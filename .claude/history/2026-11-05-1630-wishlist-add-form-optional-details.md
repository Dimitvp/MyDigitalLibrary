# Wishlist add form: optional cover, publisher, pages, cover type, categories

**Date:** 2026-11-05
**Context:** The owner wanted to fill in the cover, page count, publisher,
cover type and category right when adding a book to the wishlist, instead
of adding it bare and then opening the edit page. All of them optional.
**Status:** Complete on branch `feat/wishlist-add-form-edition-fields`,
running in local Docker. Not deployed to production yet.

## What changed

- The add form (`/wishlist/add`) has a collapsible "Още данни (по избор)"
  section with: cover image upload (with preview), publisher, page count
  (hidden for audiobooks), cover type (only for physical) and the shared
  genre picker for categories. Collapsed by default, so the quick-add flow
  looks the same as before.
- `CreateWishlistEntryRequest` takes optional `Publisher`, `PageCount`,
  `CoverType`. `WishlistService.CreateAsync` now creates the preferred
  edition when *any* edition detail is given (`HasEditionDetails`), not only
  ISBN/language. `CoverType.Unknown` alone doesn't count as a detail.
- Categories go through the existing `work.genreNames` (resolve-or-create).
- The cover is uploaded after the entry is created, via the existing
  `/editions/{id}/cover` endpoint. `ensureEditionId`/`linkEdition` moved
  from the edit page into `WishlistApiService` (plus `uploadCover(entry, file)`)
  so the add and edit pages share them.
- If the entry is created but the cover upload fails, the user lands on the
  entry's edit page (retry the cover there) rather than staying on the add
  form, where re-submitting would create a duplicate.
- Genre picker: Enter in the "new category" / rename inputs no longer
  submits the surrounding `<form>` (also affected the library add form).

## Files changed

- `src/MyDigitalLibrary.Application/Wishlist/WishlistEntryDto.cs`, `WishlistService.cs`
- `tests/MyDigitalLibrary.Api.IntegrationTests/Wishlist/WishlistEndpointsTests.cs` (2 new tests)
- `src/web/src/app/core/api/models.ts`
- `src/web/src/app/features/wishlist/wishlist-api.service.ts`
- `src/web/src/app/features/wishlist/wishlist-form/*`
- `src/web/src/app/features/wishlist/wishlist-edit/wishlist-edit.page.ts`
- `src/web/src/app/shared/ui/genre-picker/genre-picker.component.html`
- `src/web/public/assets/i18n/bg.json`, `en.json`

## Notes

- No migration: everything maps onto existing Edition/Work columns.
- The local `db` container had been stopped for weeks (API crash-looping on
  startup); started it again as part of the local redeploy.
