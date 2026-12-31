namespace Jellyfin.Plugin.Ifdb.Api;

/// <summary>
/// An image found on a fanedit's detail page.
/// </summary>
internal sealed class IfdbImage
{
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the width, when it could be read from the page or the file name.
    /// </summary>
    public int? Width { get; set; }

    /// <summary>
    /// Gets or sets the height, when it could be read from the page or the file name.
    /// </summary>
    public int? Height { get; set; }

    /// <summary>
    /// Gets or sets the width divided by the height, when the page shows it. Known more often than
    /// the size, because a page's thumbnails have the same shape as the images they stand for.
    /// </summary>
    public double? AspectRatio { get; set; }

    /// <summary>
    /// Gets a value indicating whether the image is wide enough for a backdrop or thumb, like a
    /// "Fanedit of the Month" banner or a film still.
    /// </summary>
    public bool IsWide => AspectRatio >= 1.6;

    /// <summary>
    /// Gets a value indicating whether the image is wider than any poster. Between a poster and
    /// <see cref="IsWide"/> are printable disc covers: front, spine and back in one picture.
    /// </summary>
    public bool IsLandscape => AspectRatio > 1.2;
}
