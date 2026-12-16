using FluentAssertions;
using MyDigitalLibrary.Application.Import;
using MyDigitalLibrary.Application.Import.Enrichment;
using NSubstitute;
using static MyDigitalLibrary.Application.Tests.Import.Enrichment.EnrichmentTestData;

namespace MyDigitalLibrary.Application.Tests.Import.Enrichment;

public class BookEnrichmentPipelineTests
{
    private readonly IBookMetadataLookup _metadataLookup = Substitute.For<IBookMetadataLookup>();

    [Fact]
    public async Task Runs_every_needed_step_in_order_against_a_single_metadata_lookup()
    {
        var metadata = Metadata(DuneCover, ["Science Fiction"]);
        _metadataLookup.FindAsync(Arg.Any<BookEnrichment>(), Arg.Any<CancellationToken>()).Returns(metadata);
        var pipeline = new BookEnrichmentPipeline(_metadataLookup, [new CoverLookupStep(), new FixedGenreStep("Фантастика")]);

        var result = await pipeline.EnrichAsync(Dune(), CancellationToken.None);

        result.CoverUrl.Should().Be(DuneCover);
        result.GenreNames.Should().Equal("Фантастика");
        await _metadataLookup.Received(1).FindAsync(Arg.Any<BookEnrichment>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Skips_the_lookup_entirely_when_no_step_has_anything_to_fill()
    {
        var complete = Dune() with { CoverUrl = DuneCover, GenreNames = ["Фантастика"] };
        var pipeline = new BookEnrichmentPipeline(_metadataLookup, [new CoverLookupStep(), new FixedGenreStep("Друго")]);

        var result = await pipeline.EnrichAsync(complete, CancellationToken.None);

        result.Should().Be(complete);
        await _metadataLookup.DidNotReceive().FindAsync(Arg.Any<BookEnrichment>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Returns_the_book_unchanged_when_no_metadata_is_found()
    {
        _metadataLookup.FindAsync(Arg.Any<BookEnrichment>(), Arg.Any<CancellationToken>()).Returns((BookMetadataCandidate?)null);
        var pipeline = new BookEnrichmentPipeline(_metadataLookup, [new CoverLookupStep(), new FixedGenreStep("Фантастика")]);
        var book = Dune();

        var result = await pipeline.EnrichAsync(book, CancellationToken.None);

        result.Should().Be(book);
    }

    [Fact]
    public async Task Only_runs_the_steps_that_are_still_needed()
    {
        _metadataLookup.FindAsync(Arg.Any<BookEnrichment>(), Arg.Any<CancellationToken>()).Returns(Metadata(DuneCover));
        var genreStep = new FixedGenreStep("Друго");
        var pipeline = new BookEnrichmentPipeline(_metadataLookup, [new CoverLookupStep(), genreStep]);

        var result = await pipeline.EnrichAsync(Dune() with { GenreNames = ["Фантастика"] }, CancellationToken.None);

        result.GenreNames.Should().Equal("Фантастика");
        result.CoverUrl.Should().Be(DuneCover);
        genreStep.WasApplied.Should().BeFalse();
    }

    private sealed class FixedGenreStep(string genreName) : IBookEnrichmentStep
    {
        public bool WasApplied { get; private set; }

        public bool IsNeededFor(BookEnrichment book) => !book.HasGenres;

        public Task<BookEnrichment> ApplyAsync(BookEnrichment book, BookMetadataCandidate metadata, CancellationToken ct)
        {
            WasApplied = true;
            return Task.FromResult(book with { GenreNames = [genreName] });
        }
    }
}
