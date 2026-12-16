using FluentAssertions;
using MyDigitalLibrary.Application.Import;
using MyDigitalLibrary.Application.Import.Enrichment;
using MyDigitalLibrary.Domain.ValueObjects;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using static MyDigitalLibrary.Application.Tests.Import.Enrichment.EnrichmentTestData;

namespace MyDigitalLibrary.Application.Tests.Import.Enrichment;

public class ProviderBookMetadataLookupTests
{
    private static readonly Uri SearchCover = new("https://covers.openlibrary.org/b/id/2-L.jpg");

    private readonly IBookMetadataProvider _provider = Substitute.For<IBookMetadataProvider>();
    private readonly ProviderBookMetadataLookup _lookup;

    public ProviderBookMetadataLookupTests() => _lookup = new ProviderBookMetadataLookup(new CompositeBookMetadataProvider([_provider]));

    [Fact]
    public async Task Uses_the_isbn_result_without_searching_when_it_has_a_cover()
    {
        _provider.LookupByIsbnAsync(DuneIsbn, Arg.Any<CancellationToken>()).Returns(Metadata(DuneCover, ["Fiction"]));

        var result = await _lookup.FindAsync(Dune(), CancellationToken.None);

        result!.CoverUrl.Should().Be(DuneCover);
        result.Genres.Should().Equal("Fiction");
        await _provider.DidNotReceive().SearchAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Borrows_only_the_cover_from_a_title_search_when_the_isbn_result_has_none()
    {
        _provider.LookupByIsbnAsync(DuneIsbn, Arg.Any<CancellationToken>()).Returns(Metadata(coverUrl: null, ["Fiction"]));
        _provider.SearchAsync("Dune", Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(Metadata(SearchCover, ["Something else"], providerKey: "search"));

        var result = await _lookup.FindAsync(Dune(), CancellationToken.None);

        result!.CoverUrl.Should().Be(SearchCover);
        result.Genres.Should().Equal("Fiction");
        result.ProviderKey.Should().Be("open-library");
    }

    [Fact]
    public async Task Falls_back_to_a_title_search_for_a_book_without_an_isbn()
    {
        _provider.SearchAsync("Dune", Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>()).Returns(Metadata(SearchCover));
        var book = BookEnrichment.For("Dune", ["Frank Herbert"], isbn: null);

        var result = await _lookup.FindAsync(book, CancellationToken.None);

        result!.CoverUrl.Should().Be(SearchCover);
        await _provider.DidNotReceive().LookupByIsbnAsync(Arg.Any<Isbn>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Returns_null_when_no_provider_knows_the_book()
    {
        var result = await _lookup.FindAsync(Dune(), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Treats_a_provider_timeout_as_not_found()
    {
        _provider.LookupByIsbnAsync(DuneIsbn, Arg.Any<CancellationToken>()).ThrowsAsync(new TaskCanceledException("HttpClient timeout"));

        var result = await _lookup.FindAsync(Dune(), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Lets_a_caller_cancellation_propagate()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _provider.LookupByIsbnAsync(DuneIsbn, Arg.Any<CancellationToken>()).ThrowsAsync(new OperationCanceledException(cts.Token));

        var act = () => _lookup.FindAsync(Dune(), cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
