using FluentAssertions;
using MyDigitalLibrary.Application.Import.Enrichment;

namespace MyDigitalLibrary.Application.Tests.Import.Enrichment;

public class GenreKeywordMatcherTests
{
    private static readonly ExistingGenre Fiction = new(Guid.NewGuid(), "Художествена литература", null);
    private static readonly ExistingGenre PoliticsAndHistory = new(Guid.NewGuid(), "Политика и история", null);
    private static readonly ExistingGenre Science = new(Guid.NewGuid(), "Научна литература", "Science");
    private static readonly IReadOnlyList<ExistingGenre> CatalogGenres = [Fiction, PoliticsAndHistory, Science];

    private readonly GenreKeywordMatcher _matcher = new(GenreKeywordMap.Default);

    [Theory]
    [InlineData("Fiction", "Художествена литература")]
    [InlineData("Juvenile Fiction", "Художествена литература")]
    [InlineData("History", "Политика и история")]
    [InlineData("Biography & Autobiography", "Политика и история")]
    [InlineData("Computers", "Научна литература")]
    [InlineData("SCIENCE", "Научна литература")]
    public void Maps_a_provider_category_to_its_catalog_genre(string category, string expectedGenre)
        => _matcher.Match([category], CatalogGenres).Select(g => g.Name).Should().Equal(expectedGenre);

    [Fact]
    public void Matches_whole_words_only_so_nonfiction_is_not_fiction()
        => _matcher.Match(["Nonfiction"], CatalogGenres).Should().BeEmpty();

    [Fact]
    public void Matches_a_category_that_equals_a_genres_english_name()
    {
        var matcher = new GenreKeywordMatcher(new GenreKeywordMap(new Dictionary<string, IReadOnlyList<string>>()));

        matcher.Match(["science"], CatalogGenres).Should().ContainSingle().Which.Id.Should().Be(Science.Id);
    }

    [Fact]
    public void Returns_each_matching_genre_once_for_several_categories()
    {
        var matches = _matcher.Match(["History", "Political Science", "Science"], CatalogGenres);

        matches.Select(g => g.Id).Should().BeEquivalentTo([PoliticsAndHistory.Id, Science.Id]);
    }

    [Fact]
    public void Never_suggests_a_genre_that_is_not_in_the_catalog()
        => _matcher.Match(["Fiction"], [PoliticsAndHistory, Science]).Should().BeEmpty();

    [Fact]
    public void Returns_nothing_for_unknown_categories()
        => _matcher.Match(["Cooking", "Travel"], CatalogGenres).Should().BeEmpty();
}
