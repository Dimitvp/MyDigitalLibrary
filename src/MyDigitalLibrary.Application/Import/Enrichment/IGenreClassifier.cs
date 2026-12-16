namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>Maps free-text provider categories (e.g. Google Books "History") onto genres that already exist in the catalog. Never creates a genre.</summary>
public interface IGenreClassifier
{
    Task<IReadOnlyList<GenreMatch>> ClassifyAsync(IReadOnlyList<string> providerCategories, CancellationToken ct);
}
