using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Runs;
using Xunit;

namespace SimpleAgent.Tests;

public sealed class KnowledgeBaseTests
{
    [Fact]
    public void RanksOnePassagePerDocumentWithProvenanceAndBoundedContext()
    {
        var pdf = Attachment.FromPdf("manual.pdf", new PdfTextDocument(["Berlin", "Berlin rail tariffs 2026"]));
        var word = Attachment.FromWord("rules.docx", new WordTextDocument(
            [new WordPassage("Terms", "Paragraph 3", "Berlin rail tariffs")]));
        var text = Attachment.FromUtf8("schedule.txt", "Berlin rail"u8);
        var extra = Attachment.FromUtf8("city.md", "Berlin"u8);
        var knowledge = new KnowledgeBase([extra, text, word, pdf]);
        var hits = knowledge.Search("Berlin rail tariffs 2026", default);
        Assert.Equal(["manual.pdf", "rules.docx", "schedule.txt"], hits.Select(hit => hit.Document));
        Assert.StartsWith("Page 2", hits[0].Location);
        Assert.StartsWith("Paragraph 3", hits[1].Location);
        Assert.Empty(knowledge.Search("unrelated", default));
        Assert.Throws<OperationCanceledException>(() => knowledge.Search("Berlin", new CancellationToken(true)));
        var chat = AgentTask.ForChat("Berlin", [pdf], null);
        Assert.Throws<InvalidOperationException>(() => chat.WithKnowledge(knowledge, default));
    }

    [Fact]
    public void LimitsExcerptsAndRejectsDuplicateNamesAndUnsupportedSources()
    {
        var body = new string('a', 1000) + " railway " + new string('b', 1000);
        var file = Attachment.FromUtf8("trip.md", System.Text.Encoding.UTF8.GetBytes(body));
        var hit = Assert.Single(new KnowledgeBase([file]).Search("railway", default));
        Assert.Contains("railway", hit.Text);
        Assert.Equal(480, hit.Text.Length);
        Assert.Throws<ArgumentException>(() => new KnowledgeBase([file, Attachment.FromUtf8("TRIP.md", "x"u8)]));
        Assert.Throws<ArgumentException>(() => new KnowledgeBase([Attachment.FromUtf8("trip.csv", "x"u8)]));
        Assert.Throws<ArgumentException>(() => new KnowledgeBase(
            Enumerable.Range(0, 13).Select(i => Attachment.FromUtf8($"{i}.txt", "x"u8))));
    }
}
