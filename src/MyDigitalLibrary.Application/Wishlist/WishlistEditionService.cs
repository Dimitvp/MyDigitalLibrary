using Microsoft.EntityFrameworkCore;
using MyDigitalLibrary.Application.Abstractions;
using MyDigitalLibrary.Application.Catalog;
using MyDigitalLibrary.Application.Common;
using MyDigitalLibrary.Application.Editions;
using MyDigitalLibrary.Domain.Enums;
using MyDigitalLibrary.Domain.Library;

namespace MyDigitalLibrary.Application.Wishlist;

/// <summary>
/// Saves the edition details of a wish in one server-side step: re-checks that
/// a new ISBN or language doesn't turn the wish into a book the user already
/// owns, then updates the wish's edition — or, for a bare wish, creates one
/// and links it. The generic edition endpoint knows nothing about wishes, so
/// saving through it would skip the already-owned check.
/// </summary>
public sealed class WishlistEditionService(
    IApplicationDbContext db,
    BookCatalogService catalog,
    EditionService editions,
    WishlistOwnershipGuard ownershipGuard,
    WishlistService wishlist)
{
    /// <exception cref="NotFoundException">The wish doesn't exist or isn't the user's.</exception>
    /// <exception cref="ConflictException">The new details match a book the user already owns.</exception>
    public async Task<WishlistEntryDto> SaveEditionAsync(Guid entryId, UpdateEditionRequest request, Guid userId, CancellationToken ct)
    {
        var entry = await db.WishlistEntries.FirstOrDefaultAsync(w => w.Id == entryId && w.UserId == userId, ct)
            ?? throw new NotFoundException("wishlist_entry.not_found", $"Wishlist entry '{entryId}' was not found.");

        await EnsureNotTurningIntoAnOwnedBookAsync(entry, request, userId, ct);

        if (entry.PreferredEditionId is { } editionId)
            await editions.UpdateAsync(editionId, request, ct);
        else
            await CreateAndLinkEditionAsync(entry, request, ct);

        return await wishlist.GetAsync(entryId, userId, ct);
    }

    // Same rule as WishlistService.UpdateAsync: only re-check when what the
    // wish identifies (ISBN, language) changes, so saving a publisher or page
    // count never fails because of something bought since the wish was added.
    private async Task EnsureNotTurningIntoAnOwnedBookAsync(WishlistEntry entry, UpdateEditionRequest request, Guid userId, CancellationToken ct)
    {
        var current = await ownershipGuard.DescribeAsync(entry.WorkId, entry.PreferredEditionId, entry.DesiredFormat, ct);
        var wanted = current with { Isbn13 = WishedBook.ParseIsbn(request.Isbn13), Language = request.Language };

        if (wanted != current)
            await ownershipGuard.EnsureNotAlreadyOwnedAsync(wanted, userId, ct);
    }

    private async Task CreateAndLinkEditionAsync(WishlistEntry entry, UpdateEditionRequest request, CancellationToken ct)
    {
        var edition = await catalog.CreateEditionAsync(entry.WorkId, ToCreateRequest(entry.DesiredFormat, request), ct);
        entry.Update(entry.DesiredFormat, entry.Priority, edition.Id, entry.MaxPrice, entry.Note, entry.IsOutOfStock);
        await db.SaveChangesAsync(ct);
    }

    private static CreateEditionRequest ToCreateRequest(BookFormat format, UpdateEditionRequest request) => new(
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
