using System.Text.RegularExpressions;

namespace MyDigitalLibrary.Application.Import;

/// <summary>
/// Guard for free-text (title/author) search results, which are inherently
/// less certain than an ISBN lookup: a provider returns *a* result for almost
/// any query, right or wrong. Shared by every caller that accepts a
/// title-search match (wishlist cover search, import enrichment) so they all
/// reject an unrelated book the same way.
/// </summary>
public static partial class TitleSimilarity
{
    private const int MinimumSignificantWordLength = 3;

    /// <summary>
    /// Loose word-overlap check, not exact equality — providers normalize
    /// subtitles/punctuation differently. Requires at least half of the
    /// shorter title's significant words to appear in the other, which is
    /// enough to reject an unrelated book without being so strict it rejects
    /// every real match over a translated/reformatted title.
    /// </summary>
    public static bool LooksLikeAMatch(string ourTitle, string? candidateTitle)
    {
        if (string.IsNullOrWhiteSpace(ourTitle) || string.IsNullOrWhiteSpace(candidateTitle))
            return false;

        var ourWords = SignificantWords(ourTitle);
        var candidateWords = SignificantWords(candidateTitle);
        if (ourWords.Count == 0 || candidateWords.Count == 0)
            return false;

        var overlap = ourWords.Count(candidateWords.Contains);
        var shorterCount = Math.Min(ourWords.Count, candidateWords.Count);
        return overlap >= Math.Max(1, shorterCount / 2);
    }

    private static HashSet<string> SignificantWords(string title) =>
        WordPattern().Matches(title.ToLowerInvariant())
            .Select(m => m.Value)
            .Where(w => w.Length >= MinimumSignificantWordLength)
            .ToHashSet();

    [GeneratedRegex(@"[\p{L}\p{Nd}]+")]
    private static partial Regex WordPattern();
}
