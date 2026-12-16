namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// Which provider-category keywords point to which catalog genre, keyed by
/// <see cref="Domain.Catalog.Genre.Name"/>. A keyword matches a whole word or
/// phrase inside a category, case-insensitively — so "fiction" matches
/// "Juvenile Fiction" but not "Nonfiction".
/// </summary>
public sealed class GenreKeywordMap(IReadOnlyDictionary<string, IReadOnlyList<string>> keywordsByGenreName)
{
    public IReadOnlyDictionary<string, IReadOnlyList<string>> KeywordsByGenreName { get; } = keywordsByGenreName;

    /// <summary>
    /// The catalog's three buckets, following the convention the earlier
    /// manual backfills used: software and other technical books sit under
    /// science, biographies and memoirs under politics and history.
    /// </summary>
    public static GenreKeywordMap Default { get; } = new(new Dictionary<string, IReadOnlyList<string>>
    {
        ["Художествена литература"] = ["fiction", "poetry", "drama", "graphic novels"],
        ["Политика и история"] = ["history", "political science", "politics", "biography", "autobiography", "true crime"],
        ["Научна литература"] = ["science", "computers", "technology", "engineering", "mathematics", "psychology", "medical", "nature"],
    });
}
