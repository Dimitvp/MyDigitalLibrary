using MyDigitalLibrary.Application.Catalog;
using MyDigitalLibrary.Application.LibraryItems;
using MyDigitalLibrary.Domain.Enums;
using DomainWishlistEntry = MyDigitalLibrary.Domain.Library.WishlistEntry;

namespace MyDigitalLibrary.Application.Wishlist;

public sealed record WishlistEntryDto(
    Guid Id,
    Guid UserId,
    Guid WorkId,
    Guid? PreferredEditionId,
    BookFormat DesiredFormat,
    int Priority,
    MoneyDto? MaxPrice,
    string? Note,
    DateOnly AddedOn,
    bool IsFulfilled,
    bool IsOutOfStock,
    string WorkTitle,
    IReadOnlyList<string> AuthorNames,
    string? CoverImageUrl,
    string? Language,
    IReadOnlyList<string> GenreNames,
    CoverType? CoverType,
    string? Publisher);

/// <summary>
/// oneOf: either WorkId (existing work) or Work (create a new one) — see plan section 4.1.
/// Isbn13/Language/Publisher/PageCount/CoverType are all optional edition
/// details: when any of them is given (and no PreferredEditionId), CreateAsync
/// creates the edition right away and links it. Isbn13/Language also feed the
/// already-owned check.
/// </summary>
public sealed record CreateWishlistEntryRequest(
    Guid? WorkId,
    CreateWorkRequest? Work,
    BookFormat DesiredFormat,
    int Priority,
    Guid? PreferredEditionId,
    MoneyDto? MaxPrice,
    string? Note,
    bool IsOutOfStock = false,
    string? Isbn13 = null,
    string? Language = null,
    string? Publisher = null,
    int? PageCount = null,
    CoverType? CoverType = null)
{
    public bool HasEditionDetails =>
        !string.IsNullOrWhiteSpace(Isbn13) ||
        !string.IsNullOrWhiteSpace(Language) ||
        !string.IsNullOrWhiteSpace(Publisher) ||
        PageCount is not null ||
        CoverType is not null and not Domain.Enums.CoverType.Unknown;
}

public sealed record FulfillWishlistEntryRequest(Guid EditionId, AcquisitionDto Acquisition, PhysicalLocationDto? Location);

public sealed record UpdateWishlistEntryRequest(
    BookFormat DesiredFormat,
    int Priority,
    Guid? PreferredEditionId,
    MoneyDto? MaxPrice,
    string? Note,
    bool IsOutOfStock);

/// <summary>
/// CoverUrl mirrors the externally-hosted image the match was found at — the
/// UI can show it immediately, ahead of the background download that fills
/// in Entry.CoverImageUrl (the locally-hosted copy) a little later.
/// </summary>
public sealed record FindCoverResultDto(bool Found, string? CoverUrl, WishlistEntryDto Entry);

public static class WishlistEntryMapper
{
    // editionInfo is null whenever the entry has no PreferredEditionId (or it
    // doesn't resolve) — cover/language/publisher are edition-level, so they're simply
    // absent until the user picks a preferred edition.
    public static WishlistEntryDto ToDto(DomainWishlistEntry entry, WorkDisplayInfo displayInfo, EditionDisplayInfo? editionInfo) => new(
        entry.Id, entry.UserId, entry.WorkId, entry.PreferredEditionId, entry.DesiredFormat, entry.Priority,
        entry.MaxPrice is null ? null : new MoneyDto(entry.MaxPrice.Amount, entry.MaxPrice.CurrencyCode),
        entry.Note, entry.AddedOn, entry.IsFulfilled, entry.IsOutOfStock,
        displayInfo.Title, displayInfo.AuthorNames,
        editionInfo?.CoverImageUrl, editionInfo?.Language, displayInfo.GenreNames,
        editionInfo?.CoverType, editionInfo?.Publisher);
}
