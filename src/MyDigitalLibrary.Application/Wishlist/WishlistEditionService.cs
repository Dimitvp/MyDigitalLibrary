using Microsoft.EntityFrameworkCore;
using MyDigitalLibrary.Application.Abstractions;
using MyDigitalLibrary.Application.Catalog;
using MyDigitalLibrary.Application.Common;
using MyDigitalLibrary.Application.Editions;
using MyDigitalLibrary.Application.Wishlist.Ownership;

namespace MyDigitalLibrary.Application.Wishlist;

/// <summary>
/// Saves the edition details ("Издание") of a wish in one server-side step:
/// re-checks that the new ISBN/language doesn't turn the wish into a book the
/// user already owns, then updates the wish's edition — or, for a bare wish,
/// creates one and links it. Going through the generic edition endpoint
/// would skip the already-owned check entirely.
/// </summary>
public sealed class WishlistEditionService(
    IApplicationDbContext db,
    BookCatalogService catalog,
    EditionService editions,
    AlreadyOwnedGuard alreadyOwnedGuard,
    WishlistService wishlist)
{
    public async Task<WishlistEntryDto> SaveEditionAsync(Guid entryId, UpdateEditionRequest request, Guid userId, CancellationToken ct)
    {
        var entry = await db.WishlistEntries.FirstOrDefaultAsync(w => w.Id == entryId && w.UserId == userId, ct)
            ?? throw new NotFoundException("wishlist_entry.not_found", $"Wishlist entry '{entryId}' was not found.");

        var before = await alreadyOwnedGuard.DescribeAsync(entry.WorkId, entry.DesiredFormat, entry.PreferredEditionId, ct);
        var after = before with { Isbn13 = request.Isbn13, Language = request.Language };
        await alreadyOwnedGuard.EnsureChangeNotOwnedAsync(before, after, userId, ct);

        if (entry.PreferredEditionId is { } editionId)
        {
            await editions.UpdateAsync(editionId, request, ct);
        }
        else
        {
            var edition = await catalog.CreateEditionAsync(entry.WorkId, ToCreateRequest(entry.DesiredFormat, request), ct);
            entry.Update(entry.DesiredFormat, entry.Priority, edition.Id, entry.MaxPrice, entry.Note, entry.IsOutOfStock);
            await db.SaveChangesAsync(ct);
        }

        return await wishlist.GetAsync(entryId, userId, ct);
    }

    private static CreateEditionRequest ToCreateRequest(Domain.Enums.BookFormat format, UpdateEditionRequest request) => new(
        format,
        request.Isbn13,
        request.Publisher,
        request.Language,
        request.Translator,
        request.PublicationYear,
        request.PageCount,
        request.CoverType,
        request.Narrator,
        request.DurationMinutes);
}
