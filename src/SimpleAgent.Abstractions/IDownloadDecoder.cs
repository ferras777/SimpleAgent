using SimpleAgent.Models.Documents;

namespace SimpleAgent.Abstractions;

/// <summary>Limits and decodes document formats permitted in public downloads.</summary>
public interface IDownloadDecoder
{
    /// <summary>Returns the download limit for a recognized document.</summary>
    /// <param name="name">The validated file name.</param>
    int Limit(string name);

    /// <summary>Decodes a bounded download without granting local file capabilities.</summary>
    /// <param name="content">The buffered download.</param>
    /// <param name="name">The validated file name.</param>
    /// <param name="token">Cancels decoding.</param>
    Task<Attachment> DecodeAsync(Stream content, string name, CancellationToken token);
}
