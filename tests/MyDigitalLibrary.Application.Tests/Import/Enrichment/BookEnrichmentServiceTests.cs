using FluentAssertions;
using MyDigitalLibrary.Application.Import;
using MyDigitalLibrary.Application.Import.Enrichment;
using MyDigitalLibrary.Domain.Enums;
using MyDigitalLibrary.Domain.ValueObjects;
using NSubstitute;

namespace MyDigitalLibrary.Application.Tests.Import.Enrichment;

public class BookEnrichmentServiceTests
{
    private static readonly Isbn DuneIsbn = Isbn.TryCreate("9780441013593").Value;
    private static readonly Uri IsbnCover = new("https://covers.example/isbn.jpg");
    private static readonly Uri SearchCover = new("https://covers.example/search.jpg");
    private static readonly GenreMatch FictionGenre = new(Guid.NewGuid(), "Художествена литература");

    private readonly IBookMetadataProvider _provider = Substitute.For<IBookMetadataProvider>();
    private readonly IGenreClassifier _genreClassifier = Substitute.For<IGenreClassifier>();
    private readonly BookEnrichmentService _service;

    public BookEnrichmentServiceTests()
    {
        _genreClassifier.ClassifyAsync(Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>()).Returns([]);
        _genreClassifier.ClassifyAsync(Arg.Is<IReadOnlyList<string>>(c => c.Contains("Fiction")), Arg.Any<CancellationToken>())
            .Returns([FictionGenre]);

        _service = new BookEnrichmentService(new CompositeBookMetadataProvider([_provider]), _genreClassifier);
    }

    [Fact]
    public async Task Uses_the_isbn_lookup_cover_and_genres_without_a_title_search()
    {
        _provider.LookupByIsbnAsync(DuneIsbn, Arg.Any<CancellationToken>()).Returns(Candidate("Dune", IsbnCover, "Fiction"));

        var result = await _service.FindAsync(Query(BookFormat.Physical, DuneIsbn), CancellationToken.None);

        result.CoverUrl.Should().Be(IsbnCover);
        result.Genres.Should().Equal(FictionGenre);
        await _provider.DidNotReceive().SearchAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Falls_back_to_a_title_search_when_the_isbn_lookup_has_no_cover()
    {
        _provider.LookupByIsbnAsync(DuneIsbn, Arg.Any<CancellationToken>()).Returns(Candidate("Dune", coverUrl: null, "Fiction"));
        _provider.SearchAsync("Dune", Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>()).Returns(Candidate("Dune", SearchCover));

        var result = await _service.FindAsync(Query(BookFormat.Physical, DuneIsbn), CancellationToken.None);

        result.CoverUrl.Should().Be(SearchCover);
        result.Genres.Should().Equal(FictionGenre);
    }

    [Fact]
    public async Task Searches_by_title_when_there_is_no_isbn()
    {
        _provider.SearchAsync("Dune", Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>()).Returns(Candidate("Dune", SearchCover, "Fiction"));

        var result = await _service.FindAsync(Query(BookFormat.Ebook, isbn: null), CancellationToken.None);

        result.CoverUrl.Should().Be(SearchCover);
        result.Genres.Should().Equal(FictionGenre);
    }

    [Fact]
    public async Task Ignores_a_title_search_result_for_a_different_book()
    {
        _provider.SearchAsync("Dune", Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(Candidate("Cooking for Beginners", SearchCover, "Fiction"));

        var result = await _service.FindAsync(Query(BookFormat.Physical, isbn: null), CancellationToken.None);

        result.CoverUrl.Should().BeNull();
        result.Genres.Should().BeEmpty();
    }

    [Fact]
    public async Task For_an_audiobook_it_takes_no_cover_and_never_looks_up_by_isbn()
    {
        _provider.SearchAsync("Dune", Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>()).Returns(Candidate("Dune", SearchCover, "Fiction"));

        var result = await _service.FindAsync(Query(BookFormat.Audiobook, DuneIsbn), CancellationToken.None);

        result.CoverUrl.Should().BeNull("a print cover is not the audiobook's cover");
        result.Genres.Should().Equal([FictionGenre], "genre belongs to the work, so a title match still applies");
        await _provider.DidNotReceive().LookupByIsbnAsync(Arg.Any<Isbn>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Returns_nothing_when_no_provider_knows_the_book()
    {
        var result = await _service.FindAsync(Query(BookFormat.Physical, DuneIsbn), CancellationToken.None);

        result.CoverUrl.Should().BeNull();
        result.Genres.Should().BeEmpty();
    }

    private static BookEnrichmentQuery Query(BookFormat format, Isbn? isbn) => new("Dune", ["Frank Herbert"], isbn, format);

    private static BookMetadataCandidate Candidate(string title, Uri? coverUrl, params string[] genres)
        => new("test", title, null, ["Frank Herbert"], null, null, null, null, null, coverUrl, null, null, genres);
}
