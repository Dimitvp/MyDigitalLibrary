using FluentAssertions;
using MyDigitalLibrary.Application.Abstractions;
using MyDigitalLibrary.Application.Import.Enrichment;
using MyDigitalLibrary.Domain.Catalog;
using MyDigitalLibrary.Domain.Enums;
using NSubstitute;

namespace MyDigitalLibrary.Application.Tests.Import.Enrichment;

public class ImportEnrichmentStepTests
{
    private static readonly Uri FoundCover = new("https://covers.example/dune.jpg");
    private static readonly GenreMatch FoundGenre = new(Guid.NewGuid(), "Художествена литература");

    private readonly IBookEnrichmentService _enrichmentService = Substitute.For<IBookEnrichmentService>();
    private readonly ICoverDownloadQueue _coverQueue = Substitute.For<ICoverDownloadQueue>();
    private readonly ImportEnrichmentStep _step;

    public ImportEnrichmentStepTests()
    {
        _enrichmentService.FindAsync(Arg.Any<BookEnrichmentQuery>(), Arg.Any<CancellationToken>())
            .Returns(new BookEnrichment(FoundCover, [FoundGenre]));

        _step = new ImportEnrichmentStep(_enrichmentService, _coverQueue);
    }

    [Fact]
    public async Task Fills_in_a_missing_cover_and_missing_genres()
    {
        var (work, edition) = NewBook();

        await _step.ApplyAsync(new ImportedBook(work, edition, ["Frank Herbert"]), CancellationToken.None);

        work.GenreIds.Should().Equal(FoundGenre.Id);
        _coverQueue.Received(1).Enqueue(edition.Id, FoundCover);
    }

    [Fact]
    public async Task Keeps_the_genres_a_work_already_has()
    {
        var (work, edition) = NewBook();
        var existingGenreId = Guid.NewGuid();
        work.AddGenre(existingGenreId);

        await _step.ApplyAsync(new ImportedBook(work, edition, []), CancellationToken.None);

        work.GenreIds.Should().Equal(existingGenreId);
        _coverQueue.Received(1).Enqueue(edition.Id, FoundCover);
    }

    [Fact]
    public async Task Does_not_queue_a_cover_when_the_edition_already_has_one()
    {
        var (work, edition) = NewBook();
        edition.SetCoverImage(new Uri("/covers/existing.jpg", UriKind.Relative));

        await _step.ApplyAsync(new ImportedBook(work, edition, []), CancellationToken.None);

        _coverQueue.DidNotReceiveWithAnyArgs().Enqueue(default, default!);
        work.GenreIds.Should().Equal(FoundGenre.Id);
    }

    [Fact]
    public async Task Does_not_queue_a_second_cover_when_the_caller_already_requested_one()
    {
        var (work, edition) = NewBook();

        await _step.ApplyAsync(new ImportedBook(work, edition, [], CoverAlreadyRequested: true), CancellationToken.None);

        _coverQueue.DidNotReceiveWithAnyArgs().Enqueue(default, default!);
    }

    [Fact]
    public async Task Skips_the_lookup_entirely_when_nothing_is_missing()
    {
        var (work, edition) = NewBook();
        work.AddGenre(Guid.NewGuid());
        edition.SetCoverImage(new Uri("/covers/existing.jpg", UriKind.Relative));

        await _step.ApplyAsync(new ImportedBook(work, edition, []), CancellationToken.None);

        await _enrichmentService.DidNotReceiveWithAnyArgs().FindAsync(default!, default);
    }

    [Fact]
    public async Task Looks_up_by_the_books_own_title_authors_isbn_and_format()
    {
        var (work, edition) = NewBook(BookFormat.Audiobook);

        await _step.ApplyAsync(new ImportedBook(work, edition, ["Frank Herbert"]), CancellationToken.None);

        await _enrichmentService.Received(1).FindAsync(
            Arg.Is<BookEnrichmentQuery>(q =>
                q.Title == "Dune" && q.AuthorNames.SequenceEqual(new[] { "Frank Herbert" }) && q.Isbn == null && q.Format == BookFormat.Audiobook),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Leaves_the_book_unchanged_when_nothing_is_found()
    {
        _enrichmentService.FindAsync(Arg.Any<BookEnrichmentQuery>(), Arg.Any<CancellationToken>()).Returns(BookEnrichment.None);
        var (work, edition) = NewBook();

        await _step.ApplyAsync(new ImportedBook(work, edition, []), CancellationToken.None);

        work.GenreIds.Should().BeEmpty();
        _coverQueue.DidNotReceiveWithAnyArgs().Enqueue(default, default!);
    }

    [Fact]
    public async Task Fills_in_only_genres_for_a_work_without_an_edition()
    {
        var work = new Work("Dune");

        await _step.ApplyAsync(ImportedBook.WithoutEdition(work, BookFormat.Ebook, ["Frank Herbert"]), CancellationToken.None);

        work.GenreIds.Should().Equal(FoundGenre.Id);
        _coverQueue.DidNotReceiveWithAnyArgs().Enqueue(default, default!);
    }

    [Fact]
    public async Task Looks_up_a_work_without_an_edition_by_its_wished_format_and_no_isbn()
    {
        var work = new Work("Dune");

        await _step.ApplyAsync(ImportedBook.WithoutEdition(work, BookFormat.Audiobook, ["Frank Herbert"]), CancellationToken.None);

        await _enrichmentService.Received(1).FindAsync(
            Arg.Is<BookEnrichmentQuery>(q => q.Title == "Dune" && q.Isbn == null && q.Format == BookFormat.Audiobook),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Skips_the_lookup_for_a_work_without_an_edition_that_already_has_genres()
    {
        var work = new Work("Dune");
        work.AddGenre(Guid.NewGuid());

        await _step.ApplyAsync(ImportedBook.WithoutEdition(work, BookFormat.Physical, []), CancellationToken.None);

        await _enrichmentService.DidNotReceiveWithAnyArgs().FindAsync(default!, default);
    }

    private static (Work Work, Edition Edition) NewBook(BookFormat format = BookFormat.Physical)
    {
        var work = new Work("Dune");
        return (work, new Edition(work.Id, format));
    }
}
