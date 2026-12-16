using MyDigitalLibrary.Application.Import;
using MyDigitalLibrary.Application.Import.Enrichment;

namespace MyDigitalLibrary.Api.IntegrationTests.Fixtures;

/// <summary>Offline stand-in for the provider-backed metadata lookup: every book is "not found", so enrichment leaves it unchanged.</summary>
internal sealed class NoMetadataLookup : IBookMetadataLookup
{
    public Task<BookMetadataCandidate?> FindAsync(BookEnrichment book, CancellationToken ct) => Task.FromResult<BookMetadataCandidate?>(null);
}
