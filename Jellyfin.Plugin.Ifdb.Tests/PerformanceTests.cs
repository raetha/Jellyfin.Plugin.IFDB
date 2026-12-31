using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Jellyfin.Plugin.Ifdb.Api;
using Jellyfin.Plugin.Ifdb.Matching;
using Xunit;

namespace Jellyfin.Plugin.Ifdb.Tests;

/// <summary>
/// What the plugin costs per movie during a library scan, on pages the size of fanedit.org's (about
/// 150 KB). Run with IFDB_BENCHMARK=1; the times are in the test output. Requests are a second apart
/// by default, so anything well under that isn't what a scan waits for.
/// </summary>
public class PerformanceTests
{
    private const int Rounds = 50;

    private static readonly Uri EntryUrl = new("https://fanedit.org/m4s-the-hobbit-book-edit/");

    public static bool Enabled => Environment.GetEnvironmentVariable("IFDB_BENCHMARK") == "1";

    [Fact(SkipUnless = nameof(Enabled), Skip = "Benchmark; set IFDB_BENCHMARK=1 to run.")]
    public void WorkPerMovieIsSmall()
    {
        var entryPage = Fixture.Read("entry.html").Replace("</body>", Filler(150_000) + "</body>", StringComparison.Ordinal);
        var rows = string.Concat(Enumerable.Range(0, 200).Select(i =>
            "<div class=\"jrRow\"><div><div class=\"jrListingTitle\"><a href=\"/edit-" + i + "/\">A Fairly Long Fanedit Title: Episode " + i + " Extended Cut</a></div></div></div>"));
        var searchPage = "<html><body>" + rows + Filler(150_000) + "</body></html>";

        Report("Read an entry page", () => IfdbParser.ParseEntry(entryPage, EntryUrl));
        Report("Read and rank 200 search results", () => IfdbMatcher.Rank("A Fairly Long Fanedit Title Extended", IfdbParser.ParseSearchResults(searchPage, EntryUrl)));
    }

    private static string Filler(int length)
    {
        var builder = new StringBuilder(length + 100);
        while (builder.Length < length)
        {
            builder.Append("<div class=\"jrOther jrRow\"><p>Some text <a href=\"/page/\">and a link</a> to read past</p></div>");
        }

        return builder.ToString();
    }

    private static void Report(string what, Func<object?> action)
    {
        for (var i = 0; i < Rounds; i++)
        {
            action();
        }

        var clock = Stopwatch.StartNew();
        for (var i = 0; i < Rounds; i++)
        {
            action();
        }

        var each = clock.Elapsed / Rounds;
        TestContext.Current.TestOutputHelper!.WriteLine($"{what}: {each.TotalMilliseconds:F1} ms");
        Assert.True(each < TimeSpan.FromMilliseconds(250), what + " took " + each);
    }
}
