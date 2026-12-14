using SimpleAgent.Tools;
using Xunit;

namespace SimpleAgent.Tests;

[Trait("Category", "Documents")]
public sealed class FormatSelectionTests
{
    [Fact]
    public void FirstRecognizedFormatWinsBeforeTheTextFallback()
    {
        IAttachmentFormat pdf = new PdfReader();
        IAttachmentFormat text = new TextFormat();
        IAttachmentFormat[] formats = [new ImageReader(), pdf, text];
        Assert.Same(pdf, AttachmentReader.Select(formats, ".pdf"));
        Assert.Same(text, AttachmentReader.Select(formats, ".log"));
    }

    [Fact]
    public async Task BrokenRecognizedDocumentsCannotFallBackToTextAsync()
    {
        using var content = new MemoryStream("plain text"u8.ToArray());
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            AttachmentReader.ReadAsync(content, "bad.PDF", true, default));
    }

    [Theory]
    [InlineData("local.zip")]
    [InlineData("private.docx")]
    [InlineData("unknown.txt")]
    public void DownloadPolicyRejectsLocalOnlyFormats(string name) =>
        Assert.Throws<InvalidDataException>(() => new DownloadDecoder().Limit(name));
}
