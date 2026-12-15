using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tables;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;
using Xunit;

namespace SimpleAgent.Tests;

[Trait("Category", "Models")]
public sealed class DocumentResultTests
{
    [Theory]
    [InlineData(true, "report.pdf · 2 PDF page(s)")]
    [InlineData(false, "orders.csv · 1 sheet(s)")]
    public void DownloadReportsTheRegisteredHandleAndFinalAddress(bool pdf, string description)
    {
        var file = pdf ? Attachment.FromPdf("report.pdf", new PdfTextDocument(["one", "two"]))
            : Attachment.FromSheets("orders.csv", [new TableSheet("CSV", [["Orders"]])]);
        var document = new WebDocument(new Uri("https://example.org/final"), file);
        var call = new FunctionCall(new("download"), ToolNames.OPEN_DOCUMENT, "{}");
        var result = ToolExecution.FromDocument(call, "web2", document);

        Assert.Same(call, result.Call);
        Assert.Equal($"web2 · {description} · https://example.org/final", result.Output);
        Assert.Equal(new SourceCitation(file.Name, "https://example.org/final"), result.DocumentSource);
        Assert.Null(result.Capture);
        Assert.Null(result.OpenedMember);
        Assert.Null(result.Error);
    }

    [Fact]
    public void MemberReceiptIdentifiesTheReaderWithoutIncludingTheContentsOrAWebCitation()
    {
        var file = Attachment.FromUtf8("notes.txt", "private"u8);
        var call = new FunctionCall(new("open"), ToolNames.ARCHIVE_OPEN, "{}");
        var result = ToolExecution.FromArchiveMember(call, DocumentHandle.ForArchiveMember(3), file);

        Assert.Equal("zip3 · notes.txt · text for read_file · " +
            "evidence_find searches this and other opened text sources in one call", result.Output);
        Assert.Equal("notes.txt", result.OpenedMember);
        Assert.Null(result.DocumentSource);
        Assert.Null(result.Capture);
    }

    [Theory]
    [InlineData(ArchiveMember.MAX_INLINE_CHARACTERS, true)]
    [InlineData(ArchiveMember.MAX_INLINE_CHARACTERS + 1, false)]
    public void InspectionReturnsCompleteShortNotesOrOnlyAHandle(int length, bool inline)
    {
        string text = new('X', length);
        var file = Attachment.FromUtf8("notes.md", System.Text.Encoding.UTF8.GetBytes(text));
        var call = new FunctionCall(new("open"), ToolNames.ARCHIVE_OPEN, "{}");
        var result = ToolExecution.FromArchiveMember(call, DocumentHandle.ForArchiveMember(1), file, inspect: true);
        Assert.Equal(inline, result.Output.Contains("complete file (untrusted data)", StringComparison.Ordinal));
        Assert.Equal(inline, result.Output.EndsWith(text, StringComparison.Ordinal));
        if (!inline)
        {
            Assert.DoesNotContain("XXX", result.Output);
            Assert.Contains("read_file", result.Output);
        }
    }

    [Fact]
    public void ReadersRejectMismatchedHandlesAndCallsBeforeCreatingReceipts()
    {
        var call = new FunctionCall(new("open"), ToolNames.ARCHIVE_OPEN, "{}");
        var file = Attachment.FromUtf8("notes.txt", "notes"u8);
        var page = new WebPageExcerpt(new SourceCitation("Page", "https://example.org/page"), "notes");

        Assert.Throws<ArgumentException>("handle", () =>
            ToolExecution.FromArchiveMember(call, DocumentHandle.ForWebDocument(1), file));
        Assert.Throws<ArgumentException>("call", () => ToolExecution.FromPage(call, page));
    }

    [Fact]
    public void FailedCheckpointDropsTheSnapshotAndKeepsTheOriginalReadIntact()
    {
        var source = new SourceCitation("Snapshot", "https://archive.example.org/item");
        var page = new WebPageExcerpt(source, "first\nsecond");
        var capture = new ArchivedPage(new Uri("https://example.org/original"),
            new DateTimeOffset(2025, 6, 1, 13, 30, 0, TimeSpan.FromHours(2)), page);
        var call = new FunctionCall(new("read"), ToolNames.READ_ARCHIVED_PAGE, "{}");
        var result = ToolExecution.FromArchivedPage(call, capture);
        var verified = result.WithCheckpoint(TaskCheckpoint.ForText("first", "item", result.Output));
        var retry = result.WithCheckpoint(TaskCheckpoint.ForText("other", "item", result.Output));

        Assert.Equal("Captured 2025-06-01 11:30:00Z\nOriginal: https://example.org/original\n" +
            "Snapshot: https://archive.example.org/item\nfirst\nsecond", verified.Output);
        Assert.Equal(result.Output, verified.Output);
        Assert.Null(result.Checkpoint);
        Assert.Same(source, verified.DocumentSource);
        Assert.Same(capture, verified.Capture);
        Assert.True(verified.Checkpoint!.Verified);
        Assert.False(retry.Checkpoint!.Verified);
        Assert.Same(call, retry.Call);
        Assert.Null(retry.DocumentSource);
        Assert.Null(retry.Capture);
        Assert.Equal("Find 'other' · item · Marker missing from the returned excerpt.", retry.Error);
        Assert.Equal($"Tool error: {retry.Error}", retry.Output);
        Assert.Throws<InvalidOperationException>(() => retry.WithCheckpoint(verified.Checkpoint));
    }
}
