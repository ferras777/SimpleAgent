using SimpleAgent.Models.Documents;

namespace SimpleAgent.Tools;

/// <summary>Reads bounded UTF-8 input and validates record arrays for explicitly selected JSON.</summary>
internal sealed class TextFormat : IAttachmentFormat
{
    bool IAttachmentFormat.Supports(string extension) => true;

    async Task<Attachment> IAttachmentFormat.ReadAsync(Stream stream, string name, bool local, CancellationToken token)
    {
        byte[] bytes = new byte[Attachment.MAX_BYTES + 1];
        int count = await stream.ReadAtLeastAsync(bytes, bytes.Length, false, token);
        var text = Attachment.FromUtf8(name, bytes.AsSpan(0, count));
        return name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? JsonRecordReader.Decode(text, token) : text;
    }
}
