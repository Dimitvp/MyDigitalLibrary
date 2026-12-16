using MyDigitalLibrary.Domain.ValueObjects;

namespace MyDigitalLibrary.Application.Wishlist.Ownership;

/// <summary>
/// The pure rule behind "you already have this book" — kept free of EF so it
/// can be unit-tested directly. An exact ISBN match always conflicts (it
/// names one specific edition). A title match conflicts only when it's a
/// genuine 1:1 duplicate: same format AND, as far as we know, the same
/// language. Owning the ebook doesn't mean you don't also want the physical
/// copy, and owning the Bulgarian translation doesn't make wanting the
/// English original a duplicate.
/// </summary>
public static class AlreadyOwnedPolicy
{
    public static OwnedCopy? FindConflict(WishCandidate candidate, IEnumerable<OwnedCopy> ownedCopies)
    {
        var wish = Normalize(candidate);
        var owned = ownedCopies.ToList();

        if (wish.Isbn13 is not null)
        {
            var isbnMatch = owned.FirstOrDefault(o => NormalizeIsbn(o.Isbn13) == wish.Isbn13);
            if (isbnMatch is not null)
                return isbnMatch;
        }

        if (wish.Title is null)
            return null;

        return owned.FirstOrDefault(o =>
            NormalizeTitle(o.Title) == wish.Title &&
            o.Format == wish.Format &&
            LanguagesMayBeEqual(wish.Language, NormalizeLanguage(o.Language)));
    }

    /// <summary>
    /// True when an edit changes anything the check looks at. Lets an edit
    /// that only touches priority/note/price (or links a blank edition) skip
    /// the check, so wishes saved before the guard existed stay editable.
    /// </summary>
    public static bool IdentityChanged(WishCandidate before, WishCandidate after) =>
        Normalize(before) != Normalize(after);

    private static WishCandidate Normalize(WishCandidate candidate) => new(
        NormalizeTitle(candidate.Title),
        candidate.Format,
        NormalizeIsbn(candidate.Isbn13),
        NormalizeLanguage(candidate.Language));

    // Unknown on either side can't rule a duplicate out, so it counts as a match.
    private static bool LanguagesMayBeEqual(string? wanted, string? owned) =>
        wanted is null || owned is null || wanted == owned;

    private static string? NormalizeTitle(string? title) =>
        string.IsNullOrWhiteSpace(title) ? null : title.Trim().ToUpperInvariant();

    private static string? NormalizeLanguage(string? language) =>
        string.IsNullOrWhiteSpace(language) ? null : language.Trim().ToLowerInvariant();

    // An unparsable ISBN identifies nothing, so it's treated as absent.
    private static string? NormalizeIsbn(string? isbn)
    {
        if (string.IsNullOrWhiteSpace(isbn))
            return null;

        var result = Isbn.TryCreate(isbn);
        return result.IsSuccess ? result.Value.Value : null;
    }
}
