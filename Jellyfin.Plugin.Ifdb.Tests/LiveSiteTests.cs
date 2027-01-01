using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.Ifdb.Api;
using Jellyfin.Plugin.Ifdb.Configuration;
using Jellyfin.Plugin.Ifdb.Matching;
using Jellyfin.Plugin.Ifdb.Tests.Support;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.Ifdb.Tests;

/// <summary>
/// Known searches and entries checked against the real fanedit.org. Run with IFDB_LIVE_TESTS=1;
/// IFDB_USER_AGENT overrides the User-Agent. A failure means the site changed its layout, an entry
/// changed, or its bot protection blocked the request (the exception says which).
/// </summary>
public class LiveSiteTests
{
    private const string SkipReason = "Live fanedit.org test; set IFDB_LIVE_TESTS=1 to run.";

    // Shared by the tests, as it is on a server, so their requests are spaced out like the plugin's.
    private static readonly IfdbRequestState State = new();

    private readonly IfdbClient _client;

    public LiveSiteTests()
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient());
        var config = new PluginConfiguration
        {
            UserAgent = Environment.GetEnvironmentVariable("IFDB_USER_AGENT") ?? string.Empty,
        };
        _client = new IfdbClient(factory, new ListLogger(), () => config, State, TimeProvider.System);
    }

    // Normal builds never depend on the site, or on its bot protection.
    public static bool Enabled => Environment.GetEnvironmentVariable("IFDB_LIVE_TESTS") == "1";

    [Fact(SkipUnless = nameof(Enabled), Skip = SkipReason)]
    public async Task HobbitBookEditIsFoundAndMatchedAutomatically()
    {
        var scored = await IfdbMatcher.SearchAsync(_client, "M4's The Hobbit Book Edit", CancellationToken.None);

        Assert.Contains(scored, s => s.Result.Id == "m4s-the-hobbit-book-edit");
        Assert.Equal("m4s-the-hobbit-book-edit", IfdbMatcher.PickAutomaticMatch("M4's The Hobbit Book Edit", scored, 90, null)?.Result.Id);
    }

    [Fact(SkipUnless = nameof(Enabled), Skip = SkipReason)]
    public async Task HobbitBookEditDetailsAreRead()
    {
        var entry = await _client.GetEntryAsync("m4s-the-hobbit-book-edit", CancellationToken.None);

        Assert.NotNull(entry);
        Assert.Contains("Hobbit Book Edit", entry.Title, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(245, entry.RuntimeMinutes);
        Assert.False(string.IsNullOrWhiteSpace(entry.Synopsis));
        Assert.NotEmpty(entry.Images);
    }

    [Fact(SkipUnless = nameof(Enabled), Skip = SkipReason)]
    public async Task BroadSearchListsManyReadableResults()
    {
        var results = await _client.SearchAsync("star wars", CancellationToken.None);

        Assert.True(results.Count >= 5, "Expected several Star Wars fanedits, got " + results.Count);
        Assert.All(results, r =>
        {
            Assert.False(string.IsNullOrWhiteSpace(r.Id));
            Assert.False(string.IsNullOrWhiteSpace(r.Title));
        });
    }

    [Fact(SkipUnless = nameof(Enabled), Skip = SkipReason)]
    public async Task UnknownTitleFindsNothing()
        => Assert.Empty(await _client.SearchAsync("zzqx no such fanedit title zzqx", CancellationToken.None));
}
