using MyDigitalLibrary.Application.Import.Enrichment;

namespace MyDigitalLibrary.Api.IntegrationTests.Fixtures;

/// <summary>
/// Keeps integration tests off the real Open Library / Google Books APIs.
/// Finds nothing unless a test sets <see cref="Result"/> — which it should
/// reset afterwards, since the factory (and so this stub) is shared by every
/// test in a class.
/// </summary>
public sealed class StubBookEnrichmentService : IBookEnrichmentService
{
    public BookEnrichment Result { get; set; } = BookEnrichment.None;

    public Task<BookEnrichment> FindAsync(BookEnrichmentQuery query, CancellationToken ct) => Task.FromResult(Result);
}
