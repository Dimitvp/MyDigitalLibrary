namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// The standard enrichment step every import path runs on a newly created
/// book before it is saved: fills in whatever is still missing (cover,
/// genres) and never overwrites a value the caller already supplied.
/// </summary>
public interface IBookEnricher
{
    Task<BookEnrichment> EnrichAsync(BookEnrichment book, CancellationToken ct);
}
