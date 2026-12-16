using MyDigitalLibrary.Domain.Enums;

namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// Looks a book up by ISBN first, then by title/author as a fallback, and
/// turns the result into a cover URL plus catalog genres.
/// <para>
/// Audiobooks are deliberately conservative: an audiobook's ISBN (when it has
/// one at all) is not the print ISBN, and a print cover is not the audiobook's
/// cover, so no ISBN lookup and no cover are ever taken for one. Genres are a
/// property of the work, not the edition, so those are still taken from a
/// title match.
/// </para>
/// <para>
/// A title-search result is only used when its title actually resembles the
/// book's (<see cref="TitleSimilarity"/>), and never contributes an ISBN.
/// </para>
/// </summary>
public sealed class BookEnrichmentService(CompositeBookMetadataProvider metadataProvider, IGenreClassifier genreClassifier)
    : IBookEnrichmentService
{
    public async Task<BookEnrichment> FindAsync(BookEnrichmentQuery query, CancellationToken ct)
    {
        var isAudiobook = query.Format == BookFormat.Audiobook;

        var isbnMatch = !isAudiobook && query.Isbn is { } isbn
            ? (await metadataProvider.LookupByIsbnAsync(isbn, ct)).Merged
            : null;

        var needsTitleSearch = (!isAudiobook && isbnMatch?.CoverUrl is null) || isbnMatch is not { Genres.Count: > 0 };
        var titleMatch = needsTitleSearch ? await SearchByTitleAsync(query, ct) : null;

        var coverUrl = isAudiobook ? null : isbnMatch?.CoverUrl ?? titleMatch?.CoverUrl;
        var categories = isbnMatch is { Genres.Count: > 0 } ? isbnMatch.Genres : titleMatch?.Genres ?? [];
        var genres = await genreClassifier.ClassifyAsync(categories, ct);

        return new BookEnrichment(coverUrl, genres);
    }

    private async Task<BookMetadataCandidate?> SearchByTitleAsync(BookEnrichmentQuery query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query.Title))
            return null;

        var candidate = await metadataProvider.SearchAsync(query.Title, query.AuthorNames, ct);
        return candidate is not null && TitleSimilarity.LooksLikeAMatch(query.Title, candidate.Title) ? candidate : null;
    }
}
