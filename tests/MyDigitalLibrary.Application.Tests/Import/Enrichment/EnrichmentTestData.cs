using MyDigitalLibrary.Application.Import;
using MyDigitalLibrary.Application.Import.Enrichment;
using MyDigitalLibrary.Domain.ValueObjects;

namespace MyDigitalLibrary.Application.Tests.Import.Enrichment;

internal static class EnrichmentTestData
{
    public static readonly Isbn DuneIsbn = Isbn.TryCreate("9780441013593").Value;
    public static readonly Uri DuneCover = new("https://covers.openlibrary.org/b/id/1-L.jpg");

    public static BookEnrichment Dune(Isbn? isbn = null) => BookEnrichment.For("Dune", ["Frank Herbert"], isbn ?? DuneIsbn);

    public static BookMetadataCandidate Metadata(Uri? coverUrl = null, IReadOnlyList<string>? genres = null, string providerKey = "open-library")
        => new(providerKey, "Dune", null, ["Frank Herbert"], null, null, null, null, null, coverUrl, null, null, genres ?? []);
}
