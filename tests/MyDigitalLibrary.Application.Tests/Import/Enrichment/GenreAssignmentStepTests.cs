using FluentAssertions;
using MyDigitalLibrary.Application.Import.Enrichment;
using NSubstitute;
using static MyDigitalLibrary.Application.Tests.Import.Enrichment.EnrichmentTestData;

namespace MyDigitalLibrary.Application.Tests.Import.Enrichment;

public class GenreAssignmentStepTests
{
    private readonly IGenreAssigner _genreAssigner = Substitute.For<IGenreAssigner>();
    private readonly GenreAssignmentStep _step;

    public GenreAssignmentStepTests() => _step = new GenreAssignmentStep(_genreAssigner);

    [Fact]
    public void Is_needed_only_for_a_book_without_genres()
    {
        _step.IsNeededFor(Dune()).Should().BeTrue();
        _step.IsNeededFor(Dune() with { GenreNames = ["Фантастика"] }).Should().BeFalse();
    }

    [Fact]
    public async Task Assigns_the_genres_the_assigner_maps_the_provider_categories_to()
    {
        _genreAssigner.AssignAsync(Arg.Is<IReadOnlyList<string>>(c => c.SequenceEqual(new[] { "Fiction" })), Arg.Any<CancellationToken>())
            .Returns(["Художествена литература"]);

        var result = await _step.ApplyAsync(Dune(), Metadata(genres: ["Fiction"]), CancellationToken.None);

        result.GenreNames.Should().Equal("Художествена литература");
    }

    [Fact]
    public async Task Does_not_call_the_assigner_when_the_metadata_has_no_categories()
    {
        var book = Dune();

        var result = await _step.ApplyAsync(book, Metadata(genres: []), CancellationToken.None);

        result.Should().Be(book);
        await _genreAssigner.DidNotReceive().AssignAsync(Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Leaves_the_book_unchanged_when_no_category_matches_a_genre()
    {
        _genreAssigner.AssignAsync(Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>()).Returns([]);
        var book = Dune();

        var result = await _step.ApplyAsync(book, Metadata(genres: ["Desert planets"]), CancellationToken.None);

        result.Should().Be(book);
    }
}
