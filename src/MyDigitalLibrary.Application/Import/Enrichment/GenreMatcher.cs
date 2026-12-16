namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>A catalog genre as the matcher sees it: its primary name and optional English name.</summary>
public sealed record KnownGenre(string Name, string? NameEn);

/// <summary>
/// Pure matching of provider categories onto genres that already exist in the
/// catalog. Matching is case-insensitive against either the primary name or
/// the English name, and hierarchical categories such as Google Books'
/// "Fiction / Science Fiction / General" are also tried segment by segment.
/// Unmatched categories are dropped rather than turned into new genres:
/// provider subjects are noisy, and the owner's curated (mostly Bulgarian)
/// genre list should not fill up with one-off English tags.
/// </summary>
public static class GenreMatcher
{
    private const char HierarchySeparator = '/';

    public static IReadOnlyList<string> Match(IReadOnlyList<string> providerCategories, IReadOnlyList<KnownGenre> knownGenres)
    {
        var genresByAnyName = BuildLookup(knownGenres);

        return providerCategories
            .SelectMany(ExpandCategory)
            .Select(term => genresByAnyName.GetValueOrDefault(term))
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static Dictionary<string, string> BuildLookup(IReadOnlyList<KnownGenre> knownGenres)
    {
        var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var genre in knownGenres)
        {
            lookup.TryAdd(genre.Name.Trim(), genre.Name);

            if (!string.IsNullOrWhiteSpace(genre.NameEn))
                lookup.TryAdd(genre.NameEn.Trim(), genre.Name);
        }

        return lookup;
    }

    private static IEnumerable<string> ExpandCategory(string category)
    {
        var trimmed = category.Trim();
        if (trimmed.Length == 0)
            yield break;

        yield return trimmed;

        foreach (var segment in trimmed.Split(HierarchySeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            yield return segment;
    }
}
