namespace SimpleAgent.Tools;

/// <summary>Fetches a page or a same-origin resource through the public network policy.</summary>
internal interface IBrowserTransport
{
    /// <summary>Reads one bounded resource.</summary>
    /// <param name="url">The requested address.</param>
    /// <param name="token">Cancels the download.</param>
    /// <param name="origin">The owning page for a subresource.</param>
    Task<BrowserResource> FetchResourceAsync(Uri url, CancellationToken token, Uri? origin = null);
}
