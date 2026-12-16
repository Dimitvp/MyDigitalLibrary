namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>Fills in missing genres by mapping the provider's categories through an <see cref="IGenreAssigner"/>.</summary>
public sealed class GenreAssignmentStep(IGenreAssigner genreAssigner) : IBookEnrichmentStep
{
    public bool IsNeededFor(BookEnrichment book) => !book.HasGenres;

    public async Task<BookEnrichment> ApplyAsync(BookEnrichment book, BookMetadataCandidate metadata, CancellationToken ct)
    {
        if (metadata.Genres.Count == 0)
            return book;

        var genreNames = await genreAssigner.AssignAsync(metadata.Genres, ct);
        return genreNames.Count == 0 ? book : book with { GenreNames = genreNames };
    }
}
