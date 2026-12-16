namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// Fills in a missing cover URL from provider metadata (Open Library first,
/// by provider registration order). Only the URL is set here — the download
/// itself stays a background job (plan section 5.6) queued when the edition
/// is created.
/// </summary>
public sealed class CoverLookupStep : IBookEnrichmentStep
{
    public bool IsNeededFor(BookEnrichment book) => !book.HasCover;

    public Task<BookEnrichment> ApplyAsync(BookEnrichment book, BookMetadataCandidate metadata, CancellationToken ct)
        => Task.FromResult(metadata.CoverUrl is null ? book : book with { CoverUrl = metadata.CoverUrl });
}
