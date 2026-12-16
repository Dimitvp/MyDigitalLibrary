using MyDigitalLibrary.Application.Abstractions;

namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <inheritdoc cref="IImportEnrichmentStep"/>
/// <remarks>
/// The cover is queued, not downloaded here (plan section 5.6 — saving a book
/// must not wait on a cover). Callers own SaveChangesAsync, as with
/// <see cref="Catalog.BookCatalogService"/>.
/// </remarks>
public sealed class ImportEnrichmentStep(IBookEnrichmentService enrichmentService, ICoverDownloadQueue coverDownloadQueue)
    : IImportEnrichmentStep
{
    public async Task ApplyAsync(ImportedBook book, CancellationToken ct)
    {
        var needsGenres = book.Work.GenreIds.Count == 0;
        var needsCover = book.Edition is { CoverImageUrl: null } && !book.CoverAlreadyRequested;

        if (!needsGenres && !needsCover)
            return;

        var enrichment = await enrichmentService.FindAsync(ToQuery(book), ct);

        if (needsGenres)
        {
            foreach (var genre in enrichment.Genres)
                book.Work.AddGenre(genre.Id);
        }

        if (needsCover && enrichment.CoverUrl is { } coverUrl && book.Edition is { } edition)
            coverDownloadQueue.Enqueue(edition.Id, coverUrl);
    }

    private static BookEnrichmentQuery ToQuery(ImportedBook book)
        => new(book.Work.Title, book.AuthorNames, book.Edition?.Isbn13, book.Format);
}
