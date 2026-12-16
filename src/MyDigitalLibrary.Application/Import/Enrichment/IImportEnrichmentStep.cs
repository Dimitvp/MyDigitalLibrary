using MyDigitalLibrary.Domain.Catalog;

namespace MyDigitalLibrary.Application.Import.Enrichment;

/// <summary>
/// A book just created or matched by an import. <paramref name="CoverAlreadyRequested"/>
/// is true when the caller already queued a cover download for <paramref name="Edition"/>
/// (its <see cref="Edition.CoverImageUrl"/> stays null until that download finishes).
/// </summary>
public sealed record ImportedBook(Work Work, Edition Edition, IReadOnlyList<string> AuthorNames, bool CoverAlreadyRequested = false);

/// <summary>
/// The standard last step of every import path: fills in a missing cover and
/// missing genres. Only fills what is empty — never replaces a genre or a
/// cover the book already has.
/// </summary>
public interface IImportEnrichmentStep
{
    Task ApplyAsync(ImportedBook book, CancellationToken ct);
}
