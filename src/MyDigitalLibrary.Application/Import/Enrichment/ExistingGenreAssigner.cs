using Microsoft.EntityFrameworkCore;
using MyDigitalLibrary.Application.Abstractions;

namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// Assigns only genres that already exist in the catalog (see
/// <see cref="GenreMatcher"/>). The genre list is read once per instance —
/// registered as scoped, that is once per request, so a CSV import with
/// hundreds of rows doesn't re-query it for every row.
/// </summary>
public sealed class ExistingGenreAssigner(IApplicationDbContext db) : IGenreAssigner
{
    private IReadOnlyList<KnownGenre>? _knownGenres;

    public async Task<IReadOnlyList<string>> AssignAsync(IReadOnlyList<string> providerCategories, CancellationToken ct)
    {
        if (providerCategories.Count == 0)
            return [];

        _knownGenres ??= await db.Genres.AsNoTracking()
            .Select(g => new KnownGenre(g.Name, g.NameEn))
            .ToListAsync(ct);

        return GenreMatcher.Match(providerCategories, _knownGenres);
    }
}
