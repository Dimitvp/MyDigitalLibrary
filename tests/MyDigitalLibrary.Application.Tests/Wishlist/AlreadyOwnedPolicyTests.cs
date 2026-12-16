using FluentAssertions;
using MyDigitalLibrary.Application.Wishlist;
using MyDigitalLibrary.Domain.Enums;
using MyDigitalLibrary.Domain.ValueObjects;

namespace MyDigitalLibrary.Application.Tests.Wishlist;

public class AlreadyOwnedPolicyTests
{
    private const string NexusIsbn = "9780593734223";
    private const string SapiensIsbn = "9780062316097";

    [Fact]
    public void Nothing_owned_means_no_conflict()
    {
        var wish = Wish("Nexus", BookFormat.Physical);

        AlreadyOwnedPolicy.FindConflict(wish, []).Should().BeNull();
    }

    [Fact]
    public void Same_title_format_and_language_conflicts()
    {
        var owned = Owned("Nexus", BookFormat.Physical, language: "en");

        AlreadyOwnedPolicy.FindConflict(Wish("Nexus", BookFormat.Physical, language: "en"), [owned])
            .Should().Be(owned);
    }

    [Fact]
    public void Title_match_ignores_case_and_surrounding_whitespace()
    {
        var owned = Owned(" Nexus ", BookFormat.Physical);

        AlreadyOwnedPolicy.FindConflict(Wish("nexus", BookFormat.Physical), [owned]).Should().Be(owned);
    }

    [Fact]
    public void Same_title_in_a_different_format_is_a_separate_want()
    {
        var owned = Owned("Sapiens", BookFormat.Physical, language: "en");

        AlreadyOwnedPolicy.FindConflict(Wish("Sapiens", BookFormat.Ebook, language: "en"), [owned]).Should().BeNull();
    }

    [Fact]
    public void Same_title_in_a_known_different_language_is_a_separate_want()
    {
        var owned = Owned("Homo Deus", BookFormat.Physical, language: "bg");

        AlreadyOwnedPolicy.FindConflict(Wish("Homo Deus", BookFormat.Physical, language: "en"), [owned]).Should().BeNull();
    }

    [Theory]
    [InlineData(null, "en")]
    [InlineData("en", null)]
    [InlineData(" ", "bg")]
    public void An_unknown_language_on_either_side_cannot_prove_a_difference(string? wishedLanguage, string? ownedLanguage)
    {
        var owned = Owned("Nexus", BookFormat.Physical, language: ownedLanguage);

        AlreadyOwnedPolicy.FindConflict(Wish("Nexus", BookFormat.Physical, language: wishedLanguage), [owned])
            .Should().Be(owned);
    }

    [Fact]
    public void An_exact_isbn_match_conflicts_even_when_title_and_format_differ()
    {
        var owned = Owned("Nexus: A Brief History", BookFormat.Ebook, isbn: NexusIsbn);

        AlreadyOwnedPolicy.FindConflict(Wish("Something else", BookFormat.Physical, isbn: NexusIsbn), [owned])
            .Should().Be(owned);
    }

    [Fact]
    public void A_different_isbn_alone_does_not_conflict()
    {
        var owned = Owned("Sapiens", BookFormat.Physical, isbn: SapiensIsbn);

        AlreadyOwnedPolicy.FindConflict(Wish("Nexus", BookFormat.Physical, isbn: NexusIsbn), [owned]).Should().BeNull();
    }

    [Fact]
    public void An_isbn_match_wins_over_an_earlier_title_match()
    {
        var titleMatch = Owned("Nexus", BookFormat.Physical);
        var isbnMatch = Owned("Nexus (UK)", BookFormat.Physical, isbn: NexusIsbn);

        AlreadyOwnedPolicy.FindConflict(Wish("Nexus", BookFormat.Physical, isbn: NexusIsbn), [titleMatch, isbnMatch])
            .Should().Be(isbnMatch);
    }

    [Fact]
    public void A_wish_with_no_title_and_no_isbn_never_conflicts()
    {
        var owned = Owned("Nexus", BookFormat.Physical);

        AlreadyOwnedPolicy.FindConflict(Wish(null, BookFormat.Physical), [owned]).Should().BeNull();
    }

    private static WishedBook Wish(string? title, BookFormat format, string? language = null, string? isbn = null) =>
        new(title, isbn is null ? null : Isbn.TryCreate(isbn).Value, language, format);

    private static OwnedCopy Owned(string title, BookFormat format, string? language = null, string? isbn = null) =>
        new(Guid.NewGuid(), title, isbn is null ? null : Isbn.TryCreate(isbn).Value, language, format);
}
