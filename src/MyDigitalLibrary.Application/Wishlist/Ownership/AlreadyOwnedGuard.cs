using Microsoft.EntityFrameworkCore;
using MyDigitalLibrary.Application.Abstractions;
using MyDigitalLibrary.Application.Common;
using MyDigitalLibrary.Domain.Enums;

namespace MyDigitalLibrary.Application.Wishlist.Ownership;

/// <summary>
/// Blocks a wish for a book already in "Имам я", on create and on every
/// later edit that changes what the wish points at (format, edition, ISBN,
/// language). Loads the user's owned copies and applies
/// <see cref="AlreadyOwnedPolicy"/>.
/// </summary>
public sealed class AlreadyOwnedGuard(IApplicationDbContext db)
{
    public const string ErrorCode = "wishlist_entry.already_owned";

    public async Task EnsureNotOwnedAsync(WishCandidate candidate, Guid userId, CancellationToken ct)
    {
        var conflict = AlreadyOwnedPolicy.FindConflict(candidate, await LoadOwnedCopiesAsync(userId, ct));
        if (conflict is not null)
            throw AlreadyOwned(conflict);
    }

    public async Task EnsureChangeNotOwnedAsync(WishCandidate before, WishCandidate after, Guid userId, CancellationToken ct)
    {
        if (AlreadyOwnedPolicy.IdentityChanged(before, after))
            await EnsureNotOwnedAsync(after, userId, ct);
    }

    /// <summary>Describes a wish (existing or about to be saved) in the terms the check uses.</summary>
    public async Task<WishCandidate> DescribeAsync(Guid workId, BookFormat format, Guid? editionId, CancellationToken ct)
    {
        var title = await db.Works.AsNoTracking()
            .Where(w => w.Id == workId)
            .Select(w => w.Title)
            .FirstOrDefaultAsync(ct);

        if (editionId is not { } id)
            return new WishCandidate(title, format, Isbn13: null, Language: null);

        var edition = await db.Editions.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new { e.Isbn13, e.Language })
            .FirstOrDefaultAsync(ct);

        return new WishCandidate(title, format, edition?.Isbn13?.Value, edition?.Language);
    }

    private async Task<IReadOnlyList<OwnedCopy>> LoadOwnedCopiesAsync(Guid userId, CancellationToken ct)
    {
        var rows = await (
            from li in db.LibraryItems
            join e in db.Editions on li.EditionId equals e.Id
            join w in db.Works on e.WorkId equals w.Id
            where li.UserId == userId && li.Status != OwnershipStatus.Sold && li.Status != OwnershipStatus.GivenAway
            select new { WorkId = w.Id, w.Title, li.Format, e.Isbn13, e.Language })
            .AsNoTracking()
            .ToListAsync(ct);

        // Isbn is a converted value object — unwrapped in memory, not in SQL.
        return rows.Select(r => new OwnedCopy(r.WorkId, r.Title, r.Format, r.Isbn13?.Value, r.Language)).ToList();
    }

    private static ConflictException AlreadyOwned(OwnedCopy copy) =>
        new(ErrorCode,
            $"You already have '{copy.Title}' in your library.",
            new Dictionary<string, object?> { ["existingWorkId"] = copy.WorkId, ["existingWorkTitle"] = copy.Title });
}
