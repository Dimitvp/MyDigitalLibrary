using MyDigitalLibrary.Domain.Catalog;
using MyDigitalLibrary.Domain.Enums;

namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// A book just created or matched by an import. <paramref name="CoverAlreadyRequested"/>
/// is true when the caller already queued a cover download for <paramref name="Edition"/>
/// (its <see cref="Edition.CoverImageUrl"/> stays null until that download finishes).
/// <paramref name="Edition"/> is null for a work without an edition yet (a bare wish):
/// then only genres can be filled in, looked up by <see cref="Format"/>.
/// </summary>
public sealed record ImportedBook(Work Work, Edition? Edition, IReadOnlyList<string> AuthorNames, bool CoverAlreadyRequested = false)
{
    /// <summary>The format to look the book up by — the edition's own format when there is one.</summary>
    public BookFormat Format { get; init; } = Edition?.Format ?? BookFormat.Physical;

    /// <summary>A work that has no edition yet, e.g. a wish added without edition details.</summary>
    public static ImportedBook WithoutEdition(Work work, BookFormat format, IReadOnlyList<string> authorNames)
        => new(work, Edition: null, authorNames) { Format = format };
}

/// <summary>
/// The standard last step of every import path: fills in a missing cover and
/// missing genres. Only fills what is empty — never replaces a genre or a
/// cover the book already has.
/// </summary>
public interface IImportEnrichmentStep
{
    Task ApplyAsync(ImportedBook book, CancellationToken ct);
}
