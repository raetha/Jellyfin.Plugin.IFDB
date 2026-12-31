using System;
using Jellyfin.Plugin.Ifdb.Api;
using Jellyfin.Plugin.Ifdb.Configuration;
using Xunit;

namespace Jellyfin.Plugin.Ifdb.Tests;

public class IfdbUrlsTests
{
    [Theory]
    [InlineData("m4s-the-hobbit-book-edit", "m4s-the-hobbit-book-edit")]
    [InlineData("/m4s-the-hobbit-book-edit/", "m4s-the-hobbit-book-edit")]
    [InlineData("17071", "17071")]
    [InlineData("?p=17071", "17071")]
    [InlineData("https://fanedit.org/m4s-the-hobbit-book-edit/", "m4s-the-hobbit-book-edit")]
    [InlineData("https://ifdb.fanedit.org/m4s-the-hobbit-book-edit/reviews/", "m4s-the-hobbit-book-edit")]
    [InlineData("https://fanedit.org/m4s-the-hobbit-book-edit/discussions/12700/", "m4s-the-hobbit-book-edit")]
    [InlineData("https://fanedit.org/ifdb/star-wars-despecialized/", "ifdb/star-wars-despecialized")]
    [InlineData("https://fanedit.org/ifdb/", "ifdb")]
    [InlineData("https://ifdb.fanedit.org/?p=17071", "17071")]
    [InlineData("fanedit.org/m4s-the-hobbit-book-edit", "m4s-the-hobbit-book-edit")]
    [InlineData("https://fanedit.org/fanedit-search/search-results/?keywords=x", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void NormalizesIds(string? input, string? expected)
        => Assert.Equal(expected, IfdbUrls.NormalizeId(input));

    [Theory]
    [InlineData("m4s-the-hobbit-book-edit", "https://fanedit.org/m4s-the-hobbit-book-edit/")]
    [InlineData("17071", "https://fanedit.org/?p=17071")]
    public void BuildsEntryUrls(string id, string expected)
        => Assert.Equal(expected, IfdbUrls.BuildEntryUrl("https://fanedit.org/", id));

    [Theory]
    [InlineData(null, "https://fanedit.org")]
    [InlineData("", "https://fanedit.org")]
    [InlineData("ifdb.fanedit.org", "https://ifdb.fanedit.org")]
    [InlineData("https://ifdb.fanedit.org/some/path", "https://ifdb.fanedit.org")]
    [InlineData("ftp://fanedit.org", "https://fanedit.org")]
    public void NormalizesBaseUrls(string? input, string expected)
        => Assert.Equal(expected, IfdbUrls.NormalizeBaseUrl(input));

    [Fact]
    public void BuildsSearchUrls()
    {
        var url = IfdbUrls.BuildSearchUrl("https://fanedit.org", "M4's Hobbit & more", SearchMatchType.Any);

        Assert.Equal(
            "https://fanedit.org/fanedit-search/search-results/?query=any&scope=title&keywords=M4%27s%20Hobbit%20%26%20more&order=rdate",
            url);
    }

    [Fact]
    public void DistinguishesSearchPagesFromRedirectedEntries()
    {
        Assert.True(IfdbUrls.IsSearchUrl(new Uri("https://fanedit.org/fanedit-search/search-results/?keywords=x")));
        Assert.False(IfdbUrls.IsSearchUrl(new Uri("https://fanedit.org/m4s-the-hobbit-book-edit/")));
    }

    [Theory]
    [InlineData("https://www.youtube.com/embed/abc123?feature=oembed", "https://www.youtube.com/watch?v=abc123")]
    [InlineData("//www.youtube-nocookie.com/embed/def456", "https://www.youtube.com/watch?v=def456")]
    [InlineData("https://youtu.be/ghi789", "https://www.youtube.com/watch?v=ghi789")]
    [InlineData("https://www.youtube.com/watch?v=jkl012&t=4", "https://www.youtube.com/watch?v=jkl012")]
    [InlineData("https://www.youtube.com/embed/videoseries?list=PL1", null)]
    public void ConvertsYouTubeUrls(string input, string? expected)
        => Assert.Equal(expected, IfdbUrls.YouTubeWatchUrl(input));

    [Theory]
    [InlineData("http://", null)]
    [InlineData("?p=abc", null)]
    [InlineData("///", null)]
    public void OddIdsAreRejected(string input, string? expected)
        => Assert.Equal(expected, IfdbUrls.NormalizeId(input));

    [Theory]
    [InlineData("not a url at all", null)]
    [InlineData("https://www.youtube.com/watch?v", null)]
    [InlineData("https://www.youtube.com/watch?feature=share&v=abc", "https://www.youtube.com/watch?v=abc")]
    [InlineData("https://www.youtube.com/watch?flag&v=abc", "https://www.youtube.com/watch?v=abc")]
    [InlineData("https://www.youtube.com/embed/", null)]
    [InlineData("https://www.youtube.com/embed/https://youtu.be/MAuPFRu0k2g", "https://www.youtube.com/watch?v=MAuPFRu0k2g")]
    [InlineData("https://www.youtube.com/embed/https://www.youtube.com/watch?v=MAuPFRu0k2g&t=1", "https://www.youtube.com/watch?v=MAuPFRu0k2g")]
    [InlineData("https://www.youtube.com/embed/not%20an%20id", null)]
    public void OddYouTubeAddresses(string input, string? expected)
        => Assert.Equal(expected, IfdbUrls.YouTubeWatchUrl(input));

    [Theory]
    [InlineData("https://fanedit.org/x.jpg", true)]
    [InlineData("http://i.imgur.com/x.jpg", true)]
    [InlineData("https://fanedit.org./x.jpg", true)]
    [InlineData("ftp://fanedit.org/x.jpg", false)]
    [InlineData("file:///etc/passwd", false)]
    [InlineData("http://192.168.1.10/x.jpg", false)]
    [InlineData("http://[::1]/x.jpg", false)]
    [InlineData("http://localhost/x.jpg", false)]
    [InlineData("http://nas/x.jpg", false)]
    [InlineData("http://nas.local/x.jpg", false)]
    [InlineData("http://printer.home.arpa/x.jpg", false)]
    public void OnlyPublicWebAddressesAreFetched(string url, bool allowed)
        => Assert.Equal(allowed, IfdbUrls.IsPublicWebUrl(new Uri(url)));

    [Fact]
    public void RelativeAddressesAreNotPublicWebUrls()
        => Assert.False(IfdbUrls.IsPublicWebUrl(new Uri("/x.jpg", UriKind.Relative)));

    [Theory]
    [InlineData("http://fanedit.org/", "http://fanedit.org")]
    [InlineData("https://[bad", "https://fanedit.org")]
    public void BaseUrlSchemesAndBadAddresses(string input, string expected)
        => Assert.Equal(expected, IfdbUrls.NormalizeBaseUrl(input));

    [Theory]
    [InlineData("www.fanedit.org/m4s-the-hobbit-book-edit/", "m4s-the-hobbit-book-edit")]
    [InlineData("ifdb.fanedit.org/m4s-the-hobbit-book-edit/", "m4s-the-hobbit-book-edit")]
    public void SchemelessSiteAddressesAreIds(string input, string? expected)
        => Assert.Equal(expected, IfdbUrls.NormalizeId(input));
}
