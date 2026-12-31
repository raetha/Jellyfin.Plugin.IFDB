using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.Ifdb.Api;

/// <summary>
/// State shared by every <see cref="IfdbClient"/> on a server: the page cache, the request
/// queue that spaces requests out, and the pause after a blocked request.
/// </summary>
internal sealed class IfdbRequestState : IDisposable
{
    private readonly ConcurrentDictionary<string, CachedPage> _pages = new(StringComparer.Ordinal);
    private long _lastRequestTicks;
    private long _pausedUntilTicks;
    private int _unreportedBlock;

    // Cached pages are raw HTML (~150 KB each), so 100 is roughly 30 MB at most.
    public IfdbRequestState(int maxCachedPages = 100)
    {
        MaxCachedPages = Math.Max(1, maxCachedPages);
    }

    /// <summary>
    /// Gets the state used by the running server.
    /// </summary>
    public static IfdbRequestState Shared { get; } = new();

    public int MaxCachedPages { get; }

    public int CachedPageCount => _pages.Count;

    /// <summary>
    /// Gets the queue that lets one request to fanedit.org run at a time.
    /// </summary>
    public SemaphoreSlim RequestGate { get; } = new(1, 1);

    public DateTimeOffset LastRequest
    {
        get => new(Interlocked.Read(ref _lastRequestTicks), TimeSpan.Zero);
        set => Interlocked.Exchange(ref _lastRequestTicks, value.UtcTicks);
    }

    /// <summary>
    /// Gets the time until which nothing is asked of fanedit.org, because it blocked a request.
    /// </summary>
    public DateTimeOffset PausedUntil => new(Interlocked.Read(ref _pausedUntilTicks), TimeSpan.Zero);

    public bool TryGetPage(string url, DateTimeOffset now, [NotNullWhen(true)] out Task<IfdbPage>? fetch)
    {
        if (_pages.TryGetValue(url, out var cached)
            && cached.ExpiresAt > now
            && !cached.Fetch.IsFaulted
            && !cached.Fetch.IsCanceled)
        {
            fetch = cached.Fetch;
            return true;
        }

        fetch = null;
        return false;
    }

    public void SetPage(string url, Task<IfdbPage> fetch, DateTimeOffset expiresAt, DateTimeOffset now)
    {
        if (!_pages.ContainsKey(url))
        {
            Prune(now);
        }

        _pages[url] = new CachedPage(fetch, expiresAt);
    }

    public void RemovePage(string url) => _pages.TryRemove(url, out _);

    /// <summary>
    /// Starts a pause after a blocked request.
    /// </summary>
    /// <param name="until">When fanedit.org may be asked again.</param>
    public void Pause(DateTimeOffset until)
    {
        Interlocked.Exchange(ref _pausedUntilTicks, until.UtcTicks);
        Interlocked.Exchange(ref _unreportedBlock, 1);
    }

    /// <summary>
    /// Claims the warning about the block that started the current pause.
    /// </summary>
    /// <returns><c>true</c> for the first caller after each block, which should log the warning.</returns>
    public bool TryClaimBlockedWarning() => Interlocked.Exchange(ref _unreportedBlock, 0) == 1;

    public void Dispose() => RequestGate.Dispose();

    private void Prune(DateTimeOffset now)
    {
        if (_pages.Count < MaxCachedPages)
        {
            return;
        }

        // ConcurrentDictionary allows removing entries while enumerating it.
        foreach (var item in _pages)
        {
            if (item.Value.ExpiresAt <= now)
            {
                _pages.TryRemove(item.Key, out _);
            }
        }

        // Still full of live pages: drop the ones closest to expiring, leaving a quarter free.
        var excess = _pages.Count - (MaxCachedPages * 3 / 4);
        foreach (var key in _pages.OrderBy(i => i.Value.ExpiresAt).Take(Math.Max(0, excess)).Select(i => i.Key).ToList())
        {
            _pages.TryRemove(key, out _);
        }
    }

    private sealed class CachedPage
    {
        public CachedPage(Task<IfdbPage> fetch, DateTimeOffset expiresAt)
        {
            Fetch = fetch;
            ExpiresAt = expiresAt;
        }

        public Task<IfdbPage> Fetch { get; }

        public DateTimeOffset ExpiresAt { get; }
    }
}
