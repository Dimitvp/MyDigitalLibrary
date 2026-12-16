using MyDigitalLibrary.Domain.Enums;

namespace MyDigitalLibrary.Application.Wishlist.Ownership;

/// <summary>
/// What a wish identifies as "the book I want" for the already-owned check:
/// the work's title, the desired format, and — when an edition is known —
/// its ISBN and language. Every other wish field (priority, note, price…)
/// is irrelevant to whether the user already owns it.
/// </summary>
public sealed record WishCandidate(string? Title, BookFormat Format, string? Isbn13, string? Language);
