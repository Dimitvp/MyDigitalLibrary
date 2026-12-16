using System.Text.RegularExpressions;

namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// The pure matching half of <see cref="CatalogGenreClassifier"/>: given the
/// genres that exist, picks the ones a provider's categories point to. A
/// category also matches a genre directly by its name or English name.
/// </summary>
public sealed class GenreKeywordMatcher(GenreKeywordMap keywordMap)
{
    public IReadOnlyList<GenreMatch> Match(IReadOnlyList<string> providerCategories, IReadOnlyList<ExistingGenre> existingGenres)
    {
        if (providerCategories.Count == 0 || existingGenres.Count == 0)
            return [];

        return existingGenres
            .Where(genre => providerCategories.Any(category => Matches(category, genre)))
            .Select(genre => new GenreMatch(genre.Id, genre.Name))
            .ToList();
    }

    private bool Matches(string category, ExistingGenre genre)
    {
        if (NamesMatch(category, genre.Name) || NamesMatch(category, genre.NameEn))
            return true;

        return keywordMap.KeywordsByGenreName.TryGetValue(genre.Name, out var keywords)
            && keywords.Any(keyword => ContainsPhrase(category, keyword));
    }

    private static bool NamesMatch(string category, string? genreName)
        => genreName is not null && string.Equals(category.Trim(), genreName.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool ContainsPhrase(string category, string keyword)
        => Regex.IsMatch(category, $@"(?<![\p{{L}}\p{{Nd}}]){Regex.Escape(keyword)}(?![\p{{L}}\p{{Nd}}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}

/// <summary>The fields of a catalog genre the matcher needs.</summary>
public sealed record ExistingGenre(Guid Id, string Name, string? NameEn);
