using MyDigitalLibrary.Domain.Enums;

namespace MyDigitalLibrary.Application.Wishlist.Ownership;

/// <summary>A copy the user still has in "Имам я" (not sold or given away).</summary>
public sealed record OwnedCopy(Guid WorkId, string Title, BookFormat Format, string? Isbn13, string? Language);
