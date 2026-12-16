using Microsoft.EntityFrameworkCore;
using MyDigitalLibrary.Application.Abstractions;

namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>Loads the catalog's genres and hands them to <see cref="GenreKeywordMatcher"/>. Only ever returns genres that already exist.</summary>
public sealed class CatalogGenreClassifier(IApplicationDbContext db, GenreKeywordMatcher matcher) : IGenreClassifier
{
    public async Task<IReadOnlyList<GenreMatch>> ClassifyAsync(IReadOnlyList<string> providerCategories, CancellationToken ct)
    {
        if (providerCategories.Count == 0)
            return [];

        var existingGenres = await db.Genres.AsNoTracking()
            .Select(g => new ExistingGenre(g.Id, g.Name, g.NameEn))
            .ToListAsync(ct);

        return matcher.Match(providerCategories, existingGenres);
    }
}
