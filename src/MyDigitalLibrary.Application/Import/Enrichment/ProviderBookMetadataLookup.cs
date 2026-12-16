namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// Default <see cref="IBookMetadataLookup"/> over the registered metadata
/// providers (Open Library first, then Google Books): an ISBN lookup when the
/// book has one, falling back to a title/author search when the ISBN finds
/// nothing or finds no cover. A search match is less certain than an ISBN
/// match, so when both exist only the search's cover is borrowed — every other
/// field still comes from the ISBN result.
/// </summary>
public sealed class ProviderBookMetadataLookup(CompositeBookMetadataProvider providers) : IBookMetadataLookup
{
    public async Task<BookMetadataCandidate?> FindAsync(BookEnrichment book, CancellationToken ct)
    {
        try
        {
            var byIsbn = book.Isbn is null ? null : (await providers.LookupByIsbnAsync(book.Isbn, ct)).Merged;
            if (byIsbn is { CoverUrl: not null })
                return byIsbn;

            var bySearch = await providers.SearchAsync(book.Title, book.AuthorNames, ct);

            return byIsbn is null ? bySearch : byIsbn with { CoverUrl = bySearch?.CoverUrl };
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // An HttpClient timeout surfaces as a cancellation. Enrichment is
            // best-effort and must never stop the book itself from being saved.
            return null;
        }
    }
}
