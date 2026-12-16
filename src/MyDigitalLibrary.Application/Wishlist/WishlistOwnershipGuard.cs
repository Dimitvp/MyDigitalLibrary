using Microsoft.EntityFrameworkCore;
using MyDigitalLibrary.Application.Abstractions;
using MyDigitalLibrary.Application.Common;
using MyDigitalLibrary.Domain.Enums;

namespace MyDigitalLibrary.Application.Wishlist;

/// <summary>
/// Blocks a wish for a book already in "Имам я" (LibraryItems). Loads the
/// user's current shelf and lets <see cref="AlreadyOwnedPolicy"/> decide.
/// Sold/GivenAway items don't count: the user no longer has those, so
/// wanting one again is legitimate.
/// </summary>
public sealed class WishlistOwnershipGuard(IApplicationDbContext db)
{
    public const string AlreadyOwnedErrorCode = "wishlist_entry.already_owned";

    /// <exception cref="ConflictException">The wish duplicates an owned copy.</exception>
    public async Task EnsureNotAlreadyOwnedAsync(WishedBook wish, Guid userId, CancellationToken ct)
    {
        if (wish.Isbn13 is null && string.IsNullOrWhiteSpace(wish.Title))
            return;

        var owned = await LoadOwnedCopiesAsync(userId, ct);

        if (AlreadyOwnedPolicy.FindConflict(wish, owned) is { } conflict)
            throw AlreadyOwned(conflict);
    }

    /// <summary>What a wish currently points at: its work's title, plus ISBN and language when it has an edition.</summary>
    public async Task<WishedBook> DescribeAsync(Guid workId, Guid? editionId, BookFormat desiredFormat, CancellationToken ct)
    {
        var title = await db.Works.AsNoTracking().Where(w => w.Id == workId).Select(w => w.Title).FirstOrDefaultAsync(ct);

        if (editionId is null)
            return new WishedBook(title, Isbn13: null, Language: null, desiredFormat);

        var edition = await db.Editions.AsNoTracking()
            .Where(e => e.Id == editionId)
            .Select(e => new { e.Isbn13, e.Language })
            .FirstAsync(ct);

        return new WishedBook(title, edition.Isbn13, edition.Language, desiredFormat);
    }

    private async Task<List<OwnedCopy>> LoadOwnedCopiesAsync(Guid userId, CancellationToken ct) =>
        await (
            from li in db.LibraryItems
            join e in db.Editions on li.EditionId equals e.Id
            join w in db.Works on e.WorkId equals w.Id
            where li.UserId == userId && li.Status != OwnershipStatus.Sold && li.Status != OwnershipStatus.GivenAway
            select new OwnedCopy(w.Id, w.Title, e.Isbn13, e.Language, li.Format))
            .AsNoTracking()
            .ToListAsync(ct);

    private static ConflictException AlreadyOwned(OwnedCopy conflict) =>
        new(AlreadyOwnedErrorCode,
            $"You already have '{conflict.Title}' in your library.",
            new Dictionary<string, object?> { ["existingWorkId"] = conflict.WorkId, ["existingWorkTitle"] = conflict.Title });
}
