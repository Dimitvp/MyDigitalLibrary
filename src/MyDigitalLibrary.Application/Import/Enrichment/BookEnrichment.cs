using MyDigitalLibrary.Application.Catalog;
using MyDigitalLibrary.Domain.ValueObjects;

namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// What an import already knows about a new book, plus the fields the
/// enrichment pipeline can fill in (cover, genres). Immutable: every
/// <see cref="IBookEnrichmentStep"/> returns a new instance instead of
/// mutating this one, so steps compose without hidden side effects.
/// </summary>
public sealed record BookEnrichment(
    string Title,
    IReadOnlyList<string> AuthorNames,
    Isbn? Isbn,
    Uri? CoverUrl,
    IReadOnlyList<string> GenreNames)
{
    public bool HasCover => CoverUrl is not null;

    public bool HasGenres => GenreNames.Count > 0;

    /// <summary>Starts an enrichment for a book the importer only knows by title/authors/ISBN.</summary>
    public static BookEnrichment For(string title, IReadOnlyList<string>? authorNames, Isbn? isbn)
        => new(title, authorNames ?? [], isbn, CoverUrl: null, GenreNames: []);

    /// <summary>
    /// Starts an enrichment for a composite create (library item / wishlist),
    /// keeping whatever cover and genres the caller already chose. An
    /// unparseable ISBN is ignored here — validating it is the edition's job.
    /// </summary>
    public static BookEnrichment For(CreateWorkRequest work, string? isbn13, Uri? coverUrl)
    {
        var isbn = string.IsNullOrWhiteSpace(isbn13) ? null : Isbn.TryCreate(isbn13) is { IsSuccess: true } parsed ? parsed.Value : null;
        return new(work.Title, work.AuthorNames ?? [], isbn, coverUrl, work.GenreNames ?? []);
    }
}
