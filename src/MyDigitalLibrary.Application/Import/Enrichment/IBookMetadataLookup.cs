namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// Finds the best available provider metadata for a book being imported, so
/// all enrichment steps share one lookup instead of each calling the
/// providers again. Never throws for "not found" or a provider failure.
/// </summary>
public interface IBookMetadataLookup
{
    Task<BookMetadataCandidate?> FindAsync(BookEnrichment book, CancellationToken ct);
}
