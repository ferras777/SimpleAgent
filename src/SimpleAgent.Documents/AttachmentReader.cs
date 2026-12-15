using SimpleAgent.Models.Documents;

namespace SimpleAgent.Tools;

/// <summary>Chooses one decoder in priority order, retaining the text fallback for unknown local extensions.</summary>
public static class AttachmentReader
{
    /// <summary>Reads a bounded local file selected by the user.</summary>
    /// <param name="path">The local path.</param>
    /// <param name="token">Cancels reading.</param>
    public static async Task<Attachment> LoadAsync(string path, CancellationToken token)
    {
        using var stream = File.OpenRead(path);
        return await ReadAsync(stream, Path.GetFileName(path), true, token);
    }

    internal static Task<Attachment> ReadAsync(Stream stream, string name, bool local, CancellationToken token) =>
        Select(_formats, Path.GetExtension(name).ToLowerInvariant()).ReadAsync(stream, name, local, token);

    internal static IAttachmentFormat Select(IEnumerable<IAttachmentFormat> formats, string extension) =>
        formats.First(format => format.Supports(extension));

    private static readonly IAttachmentFormat[] _formats =
    [
        new ArchiveReader(), new ImageReader(), new DocxReader(), new PdfReader(),
        new AudioReader(), new SpreadsheetReader(), new TextFormat()
    ];
}
