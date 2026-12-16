using FluentAssertions;
using MyDigitalLibrary.Application.Import.Enrichment;

namespace MyDigitalLibrary.Application.Tests.Import.Enrichment;

public class GenreMatcherTests
{
    private static readonly IReadOnlyList<KnownGenre> KnownGenres =
    [
        new("Фантастика", "Science Fiction"),
        new("История", "History"),
        new("Fantasy", null),
    ];

    [Fact]
    public void Matches_a_category_to_a_genre_by_its_english_name_and_returns_the_primary_name()
    {
        GenreMatcher.Match(["History"], KnownGenres).Should().Equal("История");
    }

    [Fact]
    public void Matches_a_category_to_a_genre_by_its_primary_name()
    {
        GenreMatcher.Match(["Fantasy"], KnownGenres).Should().Equal("Fantasy");
    }

    [Fact]
    public void Matching_ignores_case_and_surrounding_whitespace()
    {
        GenreMatcher.Match(["  science fiction "], KnownGenres).Should().Equal("Фантастика");
    }

    [Fact]
    public void Matches_each_segment_of_a_hierarchical_category()
    {
        GenreMatcher.Match(["Fiction / Science Fiction / General"], KnownGenres).Should().Equal("Фантастика");
    }

    [Fact]
    public void Drops_categories_that_match_no_existing_genre_instead_of_inventing_new_ones()
    {
        GenreMatcher.Match(["Desert planets", "Ecology"], KnownGenres).Should().BeEmpty();
    }

    [Fact]
    public void Returns_each_matched_genre_once()
    {
        GenreMatcher.Match(["Science Fiction", "Фантастика", "Fiction / Science Fiction"], KnownGenres).Should().Equal("Фантастика");
    }

    [Fact]
    public void Returns_nothing_when_the_catalog_has_no_genres()
    {
        GenreMatcher.Match(["History"], []).Should().BeEmpty();
    }
}
