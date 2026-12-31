using Jellyfin.Plugin.Ifdb.Matching;
using Xunit;

namespace Jellyfin.Plugin.Ifdb.Tests;

public class TitleScorerTests
{
    [Theory]
    [InlineData("M4's The Hobbit Book Edit", "M4\u2019s The Hobbit Book Edit")]
    [InlineData("Star Wars Episode I", "Star Wars: Episode I")]
    [InlineData("Amelie", "Am\u00E9lie")]
    public void PunctuationCaseAndAccentsDontMatter(string query, string candidate)
        => Assert.Equal(100, TitleScorer.Score(query, candidate));

    [Fact]
    public void QueryContainedInLongerTitleScoresHigh()
        => Assert.True(TitleScorer.Score("Hobbit Book Edit", "M4's The Hobbit Book Edit") >= 90);

    [Fact]
    public void WordOrderDoesntMatter()
        => Assert.True(TitleScorer.Score("Book Edit Hobbit", "Hobbit Book Edit") >= 90);

    [Fact]
    public void SharingOneWordScoresLow()
        => Assert.True(TitleScorer.Score("The Hobbit", "The Matrix Reloaded Fixed") < 60);

    [Fact]
    public void DifferentInstallmentsArePenalised()
    {
        var same = TitleScorer.Score("Star Wars Episode I The Phantom Edit", "Star Wars Episode I The Phantom Edit");
        var other = TitleScorer.Score("Star Wars Episode I The Phantom Edit", "Star Wars Episode II The Phantom Edit");

        Assert.Equal(100, same);
        Assert.True(other < 90);
    }

    [Theory]
    [InlineData("", "anything")]
    [InlineData(null, "anything")]
    [InlineData("anything", "")]
    public void EmptyTitlesScoreZero(string? query, string candidate)
        => Assert.Equal(0, TitleScorer.Score(query, candidate));

    [Fact]
    public void RatioMatchesRapidfuzz()
    {
        // rapidfuzz: fuzz.ratio("kitten", "sitting") == 61.538...
        Assert.Equal(61.54, TitleScorer.Ratio("kitten", "sitting"), 2);
        Assert.Equal(100, TitleScorer.PartialRatio("hobbit", "the hobbit book edit"));
    }

    [Fact]
    public void EmptyStringsScoreAsExpected()
    {
        Assert.Equal(100, TitleScorer.Ratio(string.Empty, string.Empty));
        Assert.Equal(0, TitleScorer.Ratio(string.Empty, "a"));
        Assert.Equal(0, TitleScorer.Ratio("a", string.Empty));
        Assert.Equal(0, TitleScorer.PartialRatio(string.Empty, "abc"));
        Assert.Equal(100, TitleScorer.PartialRatio("the hobbit book edit", "hobbit"));
    }

    [Fact]
    public void NumberedInstallmentsArePenalisedToo()
        => Assert.True(TitleScorer.Score("Alien 3 Assembly Cut", "Alien 4 Assembly Cut") < 90);

    [Fact]
    public void InstallmentNumbersOnOnlyOneSideArentPenalised()
    {
        Assert.True(TitleScorer.Score("Alien 3 Assembly Cut", "Alien Assembly Cut") >= TitleScorer.Score("Alien 3 Assembly Cut", "Alien 4 Assembly Cut"));
        Assert.True(TitleScorer.Score("Alien Assembly Cut", "Alien 3 Assembly Cut") >= 80);
    }

    [Theory]
    [InlineData("Heat", "Blade Runner: The Theatrical Cut")]
    [InlineData("It", "The Hobbit: Extended Edition")]
    public void PartOfAWordIsntAMatch(string query, string candidate)
        => Assert.True(TitleScorer.Score(query, candidate) < 60);

    [Theory]
    [InlineData("Star Wars Episode 4 Despecialized", "Star Wars Episode IV Despecialized")]
    [InlineData("Rocky 5 Redux", "Rocky V Redux")]
    [InlineData("Halloween 06 Redux", "Halloween 6 Redux")]
    public void TheSameInstallmentWrittenDifferentlyIsntPenalised(string query, string candidate)
        => Assert.True(TitleScorer.Score(query, candidate) >= 90);

    [Theory]
    [InlineData("\u041C\u043E\u0441\u043A\u0432\u0430", "\u041C\u043E\u0441\u043A\u0432\u0430", 100)]
    [InlineData("\u4E03\u4EBA\u306E\u4F8D", "\u7F85\u751F\u9580", 0)]
    public void OtherAlphabetsAreCompared(string query, string candidate, int expected)
        => Assert.Equal(expected, TitleScorer.Score(query, candidate));
}
