namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>Turns provider categories/subjects into the names of genres the catalog should assign.</summary>
public interface IGenreAssigner
{
    Task<IReadOnlyList<string>> AssignAsync(IReadOnlyList<string> providerCategories, CancellationToken ct);
}
