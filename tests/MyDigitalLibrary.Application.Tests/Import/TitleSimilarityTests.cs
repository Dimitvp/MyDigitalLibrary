using FluentAssertions;
using MyDigitalLibrary.Application.Import;

namespace MyDigitalLibrary.Application.Tests.Import;

public class TitleSimilarityTests
{
    [Theory]
    [InlineData("Dune", "Dune")]
    [InlineData("A Brief History of Time", "A Brief History of Time: From the Big Bang to Black Holes")]
    [InlineData("Clean Architecture", "clean architecture!")]
    [InlineData("Произходът на видовете", "Произходът на видовете")]
    public void Accepts_titles_that_share_most_significant_words(string ourTitle, string candidateTitle)
        => TitleSimilarity.LooksLikeAMatch(ourTitle, candidateTitle).Should().BeTrue();

    [Theory]
    [InlineData("Dune", "Foundation")]
    [InlineData("The Selfish Gene", "Cooking for Beginners")]
    [InlineData("Dune", null)]
    [InlineData("Dune", "   ")]
    [InlineData("", "Dune")]
    public void Rejects_unrelated_or_missing_titles(string ourTitle, string? candidateTitle)
        => TitleSimilarity.LooksLikeAMatch(ourTitle, candidateTitle).Should().BeFalse();
}
