using Jellyfin.Plugin.Ifdb.Matching;
using Xunit;

namespace Jellyfin.Plugin.Ifdb.Tests;

public class TitleArticleTests
{
    [Theory]
    [InlineData("Dark Knight, The", "The Dark Knight")]
    [InlineData("Dark Knight: IMAX 1.43:1 Restoration, The", "The Dark Knight: IMAX 1.43:1 Restoration")]
    [InlineData("New Hope, A", "A New Hope")]
    [InlineData("Unexpected Journey, An", "An Unexpected Journey")]
    public void AFinalArticleMovesToTheFront(string title, string expected)
        => Assert.Equal(expected, TitleArticle.MoveToFront(title));

    [Theory]
    [InlineData("The Dark Knight")]
    [InlineData("Hobbit, The: The Book Edit")]
    [InlineData("Good, the Bad, the")]
    [InlineData("Plan A")]
    [InlineData("Team, Theatrical")]
    [InlineData(", The")]
    [InlineData("")]
    public void OtherTitlesStayAsTheyAre(string title)
        => Assert.Equal(title, TitleArticle.MoveToFront(title));
}
