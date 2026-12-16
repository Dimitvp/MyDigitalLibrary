using MyDigitalLibrary.Domain.Enums;
using MyDigitalLibrary.Domain.ValueObjects;

namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>What is known about a book being imported, used to look up what it is missing.</summary>
public sealed record BookEnrichmentQuery(string Title, IReadOnlyList<string> AuthorNames, Isbn? Isbn, BookFormat Format);

/// <summary>An existing catalog genre that a provider's categories were matched to.</summary>
public sealed record GenreMatch(Guid Id, string Name);

/// <summary>
/// Cover and genres found for a book. <see cref="CoverUrl"/> is an external
/// URL still to be downloaded; <see cref="Genres"/> only ever names genres
/// that already exist in the catalog.
/// </summary>
public sealed record BookEnrichment(Uri? CoverUrl, IReadOnlyList<GenreMatch> Genres)
{
    public static BookEnrichment None { get; } = new(null, []);
}
