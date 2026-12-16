using FluentAssertions;
using MyDigitalLibrary.Application.Catalog;
using MyDigitalLibrary.Application.Import.Enrichment;
using static MyDigitalLibrary.Application.Tests.Import.Enrichment.EnrichmentTestData;

namespace MyDigitalLibrary.Application.Tests.Import.Enrichment;

public class BookEnrichmentTests
{
    private static readonly CreateWorkRequest DuneWork = new("Dune", null, null, null, ["Frank Herbert"], null, null, ["Фантастика"]);

    [Fact]
    public void A_composite_create_keeps_the_callers_cover_and_genres()
    {
        var book = BookEnrichment.For(DuneWork, "9780441013593", DuneCover);

        book.Isbn.Should().Be(DuneIsbn);
        book.CoverUrl.Should().Be(DuneCover);
        book.GenreNames.Should().Equal("Фантастика");
    }

    [Fact]
    public void An_unparseable_isbn_is_ignored_rather_than_rejected()
    {
        var book = BookEnrichment.For(DuneWork, "not-an-isbn", coverUrl: null);

        book.Isbn.Should().BeNull();
    }

    [Fact]
    public void Missing_authors_and_genres_become_empty_lists()
    {
        var book = BookEnrichment.For(new CreateWorkRequest("Dune", null, null, null, null, null, null), null, null);

        book.AuthorNames.Should().BeEmpty();
        book.HasGenres.Should().BeFalse();
        book.HasCover.Should().BeFalse();
    }
}
