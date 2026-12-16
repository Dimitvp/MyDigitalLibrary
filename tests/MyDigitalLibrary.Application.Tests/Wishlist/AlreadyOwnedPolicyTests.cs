using FluentAssertions;
using MyDigitalLibrary.Application.Wishlist.Ownership;
using MyDigitalLibrary.Domain.Enums;

namespace MyDigitalLibrary.Application.Tests.Wishlist;

public class AlreadyOwnedPolicyTests
{
    private const string DuneIsbn13 = "9780441013593";
    private const string DuneIsbn10 = "0441013597";
    private const string OtherIsbn13 = "9780306406157";

    [Fact]
    public void Nothing_owned_means_no_conflict()
    {
        AlreadyOwnedPolicy.FindConflict(Wish("Dune"), []).Should().BeNull();
    }

    [Fact]
    public void Same_title_format_and_language_conflicts()
    {
        var owned = Owned("Dune", language: "en");

        AlreadyOwnedPolicy.FindConflict(Wish("Dune", language: "en"), [owned]).Should().Be(owned);
    }

    [Fact]
    public void Title_match_ignores_case_and_surrounding_whitespace()
    {
        var owned = Owned("Dune");

        AlreadyOwnedPolicy.FindConflict(Wish("  dUNE "), [owned]).Should().Be(owned);
    }

    [Fact]
    public void Same_title_in_a_different_format_is_a_separate_want()
    {
        var owned = Owned("Dune", format: BookFormat.Ebook);

        AlreadyOwnedPolicy.FindConflict(Wish("Dune", format: BookFormat.Physical), [owned]).Should().BeNull();
    }

    [Fact]
    public void Same_title_in_a_different_known_language_is_a_separate_want()
    {
        var owned = Owned("Dune", language: "bg");

        AlreadyOwnedPolicy.FindConflict(Wish("Dune", language: "en"), [owned]).Should().BeNull();
    }

    [Theory]
    [InlineData(null, "en")]
    [InlineData("en", null)]
    [InlineData(null, null)]
    public void An_unknown_language_on_either_side_cannot_rule_out_a_duplicate(string? wishedLanguage, string? ownedLanguage)
    {
        var owned = Owned("Dune", language: ownedLanguage);

        AlreadyOwnedPolicy.FindConflict(Wish("Dune", language: wishedLanguage), [owned]).Should().Be(owned);
    }

    [Fact]
    public void Language_comparison_ignores_case()
    {
        var owned = Owned("Dune", language: "EN");

        AlreadyOwnedPolicy.FindConflict(Wish("Dune", language: "en"), [owned]).Should().Be(owned);
    }

    [Fact]
    public void An_isbn_match_conflicts_even_when_title_and_format_differ()
    {
        var owned = Owned("Dune (Deluxe)", format: BookFormat.Ebook, isbn: DuneIsbn13);

        AlreadyOwnedPolicy.FindConflict(Wish("Something else", isbn: DuneIsbn13), [owned]).Should().Be(owned);
    }

    [Fact]
    public void An_isbn10_matches_the_same_book_stored_as_isbn13()
    {
        var owned = Owned("Dune", format: BookFormat.Ebook, isbn: DuneIsbn13);

        AlreadyOwnedPolicy.FindConflict(Wish("Other title", isbn: DuneIsbn10), [owned]).Should().Be(owned);
    }

    [Fact]
    public void An_invalid_isbn_is_ignored_rather_than_matched()
    {
        var owned = Owned("Dune", format: BookFormat.Ebook, isbn: DuneIsbn13);

        AlreadyOwnedPolicy.FindConflict(Wish("Other title", isbn: "not-an-isbn"), [owned]).Should().BeNull();
    }

    [Fact]
    public void A_different_isbn_still_falls_back_to_the_title_rule()
    {
        var owned = Owned("Dune", isbn: DuneIsbn13, language: "en");

        AlreadyOwnedPolicy.FindConflict(Wish("Dune", isbn: OtherIsbn13, language: "en"), [owned]).Should().Be(owned);
    }

    [Fact]
    public void A_wish_with_neither_title_nor_isbn_never_conflicts()
    {
        AlreadyOwnedPolicy.FindConflict(Wish(title: null), [Owned("Dune")]).Should().BeNull();
    }

    [Fact]
    public void Identity_is_unchanged_when_only_formatting_differs()
    {
        var before = Wish("Dune", isbn: DuneIsbn10, language: "EN");
        var after = Wish(" dune ", isbn: "978-0-441-01359-3", language: "en");

        AlreadyOwnedPolicy.IdentityChanged(before, after).Should().BeFalse();
    }

    [Fact]
    public void Identity_is_unchanged_when_a_blank_value_replaces_a_missing_one()
    {
        AlreadyOwnedPolicy.IdentityChanged(Wish("Dune"), Wish("Dune", isbn: " ", language: "")).Should().BeFalse();
    }

    [Fact]
    public void Changing_the_format_changes_identity()
    {
        AlreadyOwnedPolicy.IdentityChanged(Wish("Dune", format: BookFormat.Ebook), Wish("Dune", format: BookFormat.Physical))
            .Should().BeTrue();
    }

    [Fact]
    public void Adding_an_isbn_changes_identity()
    {
        AlreadyOwnedPolicy.IdentityChanged(Wish("Dune"), Wish("Dune", isbn: DuneIsbn13)).Should().BeTrue();
    }

    [Fact]
    public void Changing_the_language_changes_identity()
    {
        AlreadyOwnedPolicy.IdentityChanged(Wish("Dune", language: "bg"), Wish("Dune", language: "en")).Should().BeTrue();
    }

    private static WishCandidate Wish(string? title, BookFormat format = BookFormat.Physical, string? isbn = null, string? language = null) =>
        new(title, format, isbn, language);

    private static OwnedCopy Owned(string title, BookFormat format = BookFormat.Physical, string? isbn = null, string? language = null) =>
        new(Guid.NewGuid(), title, format, isbn, language);
}
