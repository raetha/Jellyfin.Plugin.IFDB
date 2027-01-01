using System;
using System.Linq;
using Jellyfin.Plugin.Ifdb.Api;
using Jellyfin.Plugin.Ifdb.Configuration;
using Jellyfin.Plugin.Ifdb.Providers;
using MediaBrowser.Model.Entities;
using Xunit;

namespace Jellyfin.Plugin.Ifdb.Tests;

public class MetadataMappingTests
{
    private static IfdbEntry Entry()
    {
        var entry = IfdbParser.ParseEntry(Fixture.Read("entry.html"), new Uri("https://fanedit.org/m4s-the-hobbit-book-edit/"));
        Assert.NotNull(entry);
        return entry;
    }

    [Fact]
    public void BuildsMovieFromEntry()
    {
        var movie = IfdbMetadataMapper.ToMovie(Entry(), new PluginConfiguration());

        Assert.Equal("M4\u2019s The Hobbit Book Edit", movie.Name);
        Assert.StartsWith("The Hobbit: An Unexpected Journey, ", movie.OriginalTitle, StringComparison.Ordinal);
        Assert.Equal(2015, movie.ProductionYear);
        Assert.Equal(TimeSpan.FromMinutes(245).Ticks, movie.RunTimeTicks);
        Assert.Equal(new[] { "Adventure", "Fantasy" }, movie.Genres);
        Assert.Equal(new[] { "Shortcut", "Middle-earth" }, movie.Tags);
        Assert.Equal("https://fanedit.org/m4s-the-hobbit-book-edit/", movie.HomePageUrl);
        Assert.Equal("m4s-the-hobbit-book-edit", movie.GetProviderId(Constants.ProviderIdKey));
        Assert.Equal(2, movie.RemoteTrailers.Count);
    }

    [Fact]
    public void TrustedReviewerRatingIsScaledToPercent()
    {
        var movie = IfdbMetadataMapper.ToMovie(Entry(), new PluginConfiguration());

        Assert.Equal(94.0, movie.CriticRating!.Value, 3);
        Assert.Null(movie.CommunityRating);
    }

    [Fact]
    public void ImdbIdIsOnlyStoredWhenEnabled()
    {
        var off = IfdbMetadataMapper.ToMovie(Entry(), new PluginConfiguration());
        var on = IfdbMetadataMapper.ToMovie(Entry(), new PluginConfiguration { SetImdbId = true });

        Assert.Null(off.GetProviderId(MetadataProvider.Imdb));
        Assert.Equal("tt0903624", on.GetProviderId(MetadataProvider.Imdb));
    }

    [Fact]
    public void OverviewIncludesChangesWhenEnabled()
    {
        var with = IfdbMetadataMapper.BuildOverview(Entry(), new PluginConfiguration());
        var without = IfdbMetadataMapper.BuildOverview(Entry(), new PluginConfiguration { IncludeChangesInOverview = false });

        Assert.Equal("A tighter, book-faithful Hobbit in one sitting.", without);
        Assert.NotNull(with);
        // Markdown (the web client) needs "two spaces + newline" for a line break; paragraphs are blank-line separated.
        Assert.StartsWith(without + "\n\nIntention:  \nFollow the book.\n\nEditing Details:", with, StringComparison.Ordinal);
        Assert.Contains("\n\nEditing Details:  \nRemoved Legolas  \nRemoved Tauriel & Alfrid", with, StringComparison.Ordinal);
        Assert.Contains("\n\nCuts and Additions:  \nTrimmed the barrel chase.\n\nRemoved the Dol Guldur subplot.", with, StringComparison.Ordinal);
    }

    [Fact]
    public void AFinalArticleMovesToTheFrontOfEveryTitle()
    {
        var entry = new IfdbEntry { Id = "x", Title = "Dark Knight, The" };

        Assert.Equal("The Dark Knight", IfdbMetadataMapper.ToMovie(entry, new PluginConfiguration()).Name);
        Assert.Equal("The Dark Knight", IfdbMetadataMapper.ToRemoteSearchResult(entry).Name);
        Assert.Equal("The Dark Knight", IfdbMetadataMapper.ToRemoteSearchResult(new IfdbSearchResult { Id = "x", Title = "Dark Knight, The" }).Name);
    }

    [Fact]
    public void TagsCanBeTurnedOff()
    {
        var movie = IfdbMetadataMapper.ToMovie(Entry(), new PluginConfiguration { AddFaneditTypeTags = false, AddFranchiseTags = false });

        Assert.Empty(movie.Tags);
    }

    [Fact]
    public void LandscapeImagesBecomeBackdropsAndPortraitsPosters()
    {
        var images = IfdbMetadataMapper.ToRemoteImages(Entry().Images);

        Assert.Equal(
            new[] { ImageType.Backdrop, ImageType.Thumb, ImageType.Primary },
            images.Select(i => i.Type).ToArray());
        Assert.Equal("https://ifdbphoto.tor1.cdn.digitaloceanspaces.com/original/2c/7f/a9/hobbit-cover-25-1742633521.jpg", images[2].Url);
    }

    [Fact]
    public void LandscapeOnlyEntryStillGetsAPoster()
    {
        var images = IfdbMetadataMapper.ToRemoteImages(
            [new IfdbImage { Url = "https://fanedit.org/banner-837x390.jpg", Width = 837, Height = 390, AspectRatio = 837d / 390 }]);

        Assert.Contains(images, i => i.Type == ImageType.Primary);
    }

    [Fact]
    public void SparseEntriesMapWithoutOptionalFields()
    {
        var entry = new IfdbEntry { Id = "x", Title = "X", Url = "https://fanedit.org/x/" };
        entry.Changes.Add(new IfdbChange { Text = "Unlabelled" });
        var config = new PluginConfiguration { IncludeChangesInOverview = false };

        var movie = IfdbMetadataMapper.ToMovie(entry, config);
        var search = IfdbMetadataMapper.ToRemoteSearchResult(entry);

        Assert.Null(movie.OriginalTitle);
        Assert.Null(movie.Overview);
        Assert.Null(movie.CriticRating);
        Assert.Null(movie.ProductionYear);
        Assert.Null(movie.RunTimeTicks);
        Assert.Null(search.ProductionYear);
        Assert.Null(search.ImageUrl);
        Assert.Equal("Unlabelled", IfdbMetadataMapper.BuildOverview(entry, new PluginConfiguration()));
        Assert.Empty(IfdbMetadataMapper.ToRemoteImages(entry.Images));
    }

    [Fact]
    public void ZeroRuntimeIsIgnored()
    {
        var entry = new IfdbEntry { Id = "x", Title = "X", RuntimeMinutes = 0 };

        Assert.Null(IfdbMetadataMapper.ToMovie(entry, new PluginConfiguration()).RunTimeTicks);
    }

    [Fact]
    public void ImdbIdIsntStoredWhenTheEntryHasNone()
    {
        var entry = new IfdbEntry { Id = "x", Title = "X", Url = "https://fanedit.org/x/" };

        var movie = IfdbMetadataMapper.ToMovie(entry, new PluginConfiguration { SetImdbId = true });

        Assert.Null(movie.GetProviderId(MetadataProvider.Imdb));
    }

    [Fact]
    public void DiscCoversAreOfferedAfterThePosters()
    {
        var entry = IfdbParser.ParseEntry(Fixture.Read("entry-unapproved.html"), new Uri("https://fanedit.org/the-long-weekend-recut/"));

        var images = IfdbMetadataMapper.ToRemoteImages(entry!.Images);

        Assert.Equal(
            new[] { (ImageType.Backdrop, "long-weekend-banner"), (ImageType.Thumb, "long-weekend-banner"), (ImageType.Primary, "long-weekend-poster"), (ImageType.Primary, "long-weekend-cover") },
            images.Select(i => (i.Type, string.Join('-', i.Url.Split('/')[^1].Split('-')[..3]))));
    }
}
