using SimpleAgent.Hosting;
using SimpleAgent.Models.Runs;
using Xunit;

namespace SimpleAgent.Tests;

[Trait("Category", "Integration")]
public sealed class ReviewFormatTests
{
    [Theory]
    [InlineData(ReviewVerdict.Approve, 0, "Draft approved")]
    [InlineData(ReviewVerdict.Correct, 1, "Answer corrected · 1 quoted passage")]
    [InlineData(ReviewVerdict.Correct, 2, "Answer corrected · 2 quoted passages")]
    [InlineData(ReviewVerdict.Uncertain, 0, "More evidence needed")]
    [InlineData(ReviewVerdict.Invalid, 0, "Invalid review ignored")]
    public void SummaryDistinguishesApprovalAndCorrection(ReviewVerdict verdict, int count, string expected)
    {
        var decision = new ReviewDecision(verdict, verdict == ReviewVerdict.Correct ? "42" : null, "Private",
            [.. Enumerable.Repeat(new ReviewEvidence(1, "Private"), count)]);
        Assert.Equal(expected, ReviewSummary.Describe(decision));
    }

    [Theory]
    [InlineData("approve", ReviewVerdict.Approve)]
    [InlineData("uncertain", ReviewVerdict.Uncertain)]
    [InlineData("correct", ReviewVerdict.Invalid)]
    [InlineData("approve!", ReviewVerdict.Invalid)]
    public void NullCorrectionRequiresAnExplicitNonEditingVerdict(string value, ReviewVerdict expected)
    {
        string json = $$"""{"verdict":"{{value}}","correction":null,"reason":"Check","evidence":[]}""";
        Assert.Equal(expected, Parse(json).Verdict);
    }

    [Theory]
    [InlineData("42")]
    [InlineData("{}")]
    [InlineData("""{"verdict":"approve","reason":"OK","evidence":[]}""")]
    [InlineData("""{"verdict":"approve","reason":"OK","correction":"42","evidence":[]}""")]
    [InlineData("""{"verdict":"correct","reason":"OK","correction":"42","evidence":[]}""")]
    [InlineData("""{"verdict":"approve","reason":"OK","correction":null,"evidence":[],"other":true}""")]
    [InlineData("""{"verdict":"approve","reason":"OK","reason":"OK","correction":null,"evidence":[]}""")]
    [InlineData("""{"verdict":"approve","reason":"OK","correction":null,"evidence":[null]}""")]
    [InlineData("""{"verdict":"approve","reason":" ","correction":null,"evidence":[]}""")]
    public void InvalidDecisionsCannotEditTheDraft(string json)
    {
        var result = Parse(json);
        Assert.Equal(ReviewVerdict.Invalid, result.Verdict);
        Assert.Null(result.Correction);
        Assert.NotNull(result.Rejection);
    }

    [Theory]
    [InlineData(0, "42", ReviewVerdict.Invalid)]
    [InlineData(2, "42", ReviewVerdict.Invalid)]
    [InlineData(1, " ", ReviewVerdict.Invalid)]
    [InlineData(1, "49", ReviewVerdict.Invalid)]
    [InlineData(1, "Count = 42", ReviewVerdict.Correct)]
    public void ChecksEveryCitationAgainstItsVisiblePassage(int id, string quote, ReviewVerdict expected)
    {
        var result = Parse($$"""
            {"verdict":"correct","correction":"42","reason":"Count","evidence":[{"id":{{id}},"quote":"{{quote}}"}]}
            """);
        Assert.Equal(expected, result.Verdict);
    }

    [Fact]
    public void RejectsInvalidDesktopCards()
    {
        var format = new ReviewFormat((question, answer) => false);
        var decision = format.Read("""
            {"verdict":"correct","correction":"bad","reason":"Count","evidence":[{"id":1,"quote":"42"}]}
            """, new Dictionary<int, string> { [1] = "42" }, AgentTask.ForChat("Count", [], null));
        Assert.Equal(ReviewVerdict.Invalid, decision.Verdict);
        Assert.Equal(ReviewRejection.InvalidWidget, decision.Rejection);
    }

    [Theory]
    [InlineData("bad json", ReviewRejection.MalformedPayload)]
    [InlineData("""{"verdict":"approve","reason":"","correction":null,"evidence":[]}""",
        ReviewRejection.InvalidPayload)]
    [InlineData("""{"verdict":"approve","reason":"ok","correction":"","evidence":[]}""",
        ReviewRejection.InvalidVerdict)]
    [InlineData("""{"verdict":"correct","reason":"ok","correction":"4","evidence":[]}""",
        ReviewRejection.MissingEvidence)]
    public void SeparatesContractFailuresFromMissingEvidence(string json, ReviewRejection expected)
    {
        Assert.Equal(expected, Parse(json).Rejection);
    }

    [Theory]
    [InlineData(2, "42", ReviewRejection.UnknownEvidence)]
    [InlineData(1, " ", ReviewRejection.EmptyQuote)]
    [InlineData(1, "41", ReviewRejection.QuoteMismatch)]
    [InlineData(1, "42", null)]
    public void IdentifiesTheFirstInvalidCitation(int id, string quote, ReviewRejection? expected)
    {
        var result = Parse($$"""
            {"verdict":"approve","correction":null,"reason":"Private",
             "evidence":[{"id":1,"quote":"Count"},{"id":{{id}},"quote":"{{quote}}"}]}
            """);
        Assert.Equal(expected, result.Rejection);
        if (expected is not null)
        {
            Assert.Empty(result.Evidence);
            Assert.DoesNotContain("Private", result.Reason);
        }
    }

    private static ReviewDecision Parse(string json) =>
        new ReviewFormat().Read(json, new Dictionary<int, string> { [1] = "Count = 42" },
            new AgentTask("Count", false, null));
}
