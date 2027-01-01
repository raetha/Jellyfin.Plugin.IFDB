using System;
using System.Linq;

namespace Jellyfin.Plugin.Ifdb.Matching;

/// <summary>
/// Undoes the way fanedit.org files titles under their second word ("Dark Knight, The").
/// </summary>
internal static class TitleArticle
{
    private static readonly string[] Articles = ["The", "A", "An"];

    /// <summary>
    /// Moves an article at the very end of a title, after a comma, to the front: "Dark Knight, The" becomes "The Dark Knight".
    /// </summary>
    /// <param name="title">The title.</param>
    /// <returns>The title as it's normally written.</returns>
    public static string MoveToFront(string title)
    {
        var article = Articles.FirstOrDefault(a => title.EndsWith(", " + a, StringComparison.Ordinal));
        var rest = article is null ? string.Empty : title[..^(article.Length + 2)].TrimEnd();
        return rest.Length == 0 ? title : article + " " + rest;
    }
}
