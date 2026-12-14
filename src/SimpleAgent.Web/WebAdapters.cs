using SimpleAgent.Abstractions;

namespace SimpleAgent.Tools;

/// <summary>Creates web adapters with their default network policies.</summary>
public static class WebAdapters
{
    /// <summary>Creates the shared page and download reader.</summary>
    /// <param name="decoder">The restricted public document decoder.</param>
    public static IWebReader Reader(IDownloadDecoder decoder) => new WebDocumentReader(decoder);

    /// <summary>Creates the read-only entity source.</summary>
    public static IEntityReader Entities() => new WikidataReader();
}
