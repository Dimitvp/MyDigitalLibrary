using FluentAssertions;
using MyDigitalLibrary.Application.Import.Enrichment;
using static MyDigitalLibrary.Application.Tests.Import.Enrichment.EnrichmentTestData;

namespace MyDigitalLibrary.Application.Tests.Import.Enrichment;

public class CoverLookupStepTests
{
    private readonly CoverLookupStep _step = new();

    [Fact]
    public void Is_needed_only_for_a_book_without_a_cover()
    {
        _step.IsNeededFor(Dune()).Should().BeTrue();
        _step.IsNeededFor(Dune() with { CoverUrl = DuneCover }).Should().BeFalse();
    }

    [Fact]
    public async Task Takes_the_cover_url_from_the_metadata()
    {
        var result = await _step.ApplyAsync(Dune(), Metadata(DuneCover), CancellationToken.None);

        result.CoverUrl.Should().Be(DuneCover);
    }

    [Fact]
    public async Task Leaves_the_book_unchanged_when_the_metadata_has_no_cover()
    {
        var book = Dune();

        var result = await _step.ApplyAsync(book, Metadata(coverUrl: null), CancellationToken.None);

        result.Should().Be(book);
    }
}
