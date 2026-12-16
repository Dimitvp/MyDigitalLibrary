namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>Finds a cover and catalog genres for a book. Never throws for "not found" or a provider failure — returns <see cref="BookEnrichment.None"/> parts instead.</summary>
public interface IBookEnrichmentService
{
    Task<BookEnrichment> FindAsync(BookEnrichmentQuery query, CancellationToken ct);
}
