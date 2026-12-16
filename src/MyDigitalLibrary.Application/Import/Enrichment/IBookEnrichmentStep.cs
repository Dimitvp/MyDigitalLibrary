namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// One field-filling step of the import enrichment pipeline (e.g. cover,
/// genres). Steps are registered in DI and run in registration order by
/// <see cref="BookEnrichmentPipeline"/>; adding a new kind of enrichment means
/// adding a step, not changing the importers.
/// </summary>
public interface IBookEnrichmentStep
{
    /// <summary>False when the book already has what this step provides — the step is then skipped entirely.</summary>
    bool IsNeededFor(BookEnrichment book);

    Task<BookEnrichment> ApplyAsync(BookEnrichment book, BookMetadataCandidate metadata, CancellationToken ct);
}
