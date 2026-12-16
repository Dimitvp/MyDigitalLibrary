using MyDigitalLibrary.Domain.Enums;
using MyDigitalLibrary.Domain.ValueObjects;

namespace MyDigitalLibrary.Application.Wishlist;

/// <summary>What the user wants: the book a wishlist entry would point at.</summary>
public sealed record WishedBook(string? Title, Isbn? Isbn13, string? Language, BookFormat DesiredFormat)
{
    /// <summary>An unparseable ISBN can't name an owned edition, so it simply doesn't take part in the check.</summary>
    public static Isbn? ParseIsbn(string? isbn13)
    {
        if (string.IsNullOrWhiteSpace(isbn13))
            return null;

        var result = Isbn.TryCreate(isbn13);
        return result.IsSuccess ? result.Value : null;
    }
}

/// <summary>A copy currently on the user's shelf (Sold/GivenAway already excluded).</summary>
public sealed record OwnedCopy(Guid WorkId, string Title, Isbn? Isbn13, string? Language, BookFormat Format);

/// <summary>
/// Decides whether a wish is really a re-request of a book already in
/// "Имам я". An exact ISBN match always conflicts: it names one specific
/// edition. A title match conflicts only when it is a genuine 1:1 duplicate:
/// same format and, as far as we know, the same language. Owning the ebook
/// doesn't mean you don't also want the physical copy, and owning a
/// Bulgarian edition doesn't make wanting the English original a duplicate.
/// </summary>
public static class AlreadyOwnedPolicy
{
    /// <returns>The owned copy the wish duplicates, or null when it is a legitimate new want.</returns>
    public static OwnedCopy? FindConflict(WishedBook wish, IEnumerable<OwnedCopy> owned)
    {
        var ownedCopies = owned as IReadOnlyCollection<OwnedCopy> ?? owned.ToList();

        return FindIsbnMatch(wish, ownedCopies) ?? FindTitleMatch(wish, ownedCopies);
    }

    private static OwnedCopy? FindIsbnMatch(WishedBook wish, IEnumerable<OwnedCopy> owned) =>
        wish.Isbn13 is null ? null : owned.FirstOrDefault(o => o.Isbn13 == wish.Isbn13);

    private static OwnedCopy? FindTitleMatch(WishedBook wish, IEnumerable<OwnedCopy> owned)
    {
        if (string.IsNullOrWhiteSpace(wish.Title))
            return null;

        var title = wish.Title.Trim();

        return owned.FirstOrDefault(o =>
            string.Equals(o.Title.Trim(), title, StringComparison.OrdinalIgnoreCase) &&
            o.Format == wish.DesiredFormat &&
            LanguagesMayMatch(wish.Language, o.Language));
    }

    // An unknown language on either side can't prove the copies differ, so it counts as a match.
    private static bool LanguagesMayMatch(string? wishedLanguage, string? ownedLanguage) =>
        string.IsNullOrWhiteSpace(wishedLanguage) ||
        string.IsNullOrWhiteSpace(ownedLanguage) ||
        string.Equals(wishedLanguage.Trim(), ownedLanguage.Trim(), StringComparison.OrdinalIgnoreCase);
}
