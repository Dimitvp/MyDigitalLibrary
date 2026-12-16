namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// Default <see cref="IBookEnricher"/>: looks the book up once (only if some
/// step still has work to do) and passes the result through every step that
/// needs it, in registration order.
/// </summary>
public sealed class BookEnrichmentPipeline(IBookMetadataLookup metadataLookup, IEnumerable<IBookEnrichmentStep> steps) : IBookEnricher
{
    public async Task<BookEnrichment> EnrichAsync(BookEnrichment book, CancellationToken ct)
    {
        var pendingSteps = steps.Where(step => step.IsNeededFor(book)).ToList();
        if (pendingSteps.Count == 0)
            return book;

        var metadata = await metadataLookup.FindAsync(book, ct);
        if (metadata is null)
            return book;

        foreach (var step in pendingSteps)
            book = await step.ApplyAsync(book, metadata, ct);

        return book;
    }
}
