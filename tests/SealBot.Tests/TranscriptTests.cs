using Xunit;

namespace SealBot.Tests;

public sealed class TranscriptTests
{
    [Fact]
    public void TraceOnlyStepsDoNotHideWelcomeInActivityOrAnswerMode()
    {
        var transcript = new TranscriptViewModel();
        transcript.Begin();
        transcript.Detail("MCP", null, "Discovery");
        Assert.False(transcript.HasContent);
        transcript.TraceMode = true;
        Assert.True(transcript.HasContent);
        var log = Assert.IsType<RunLogViewModel>(Assert.Single(transcript.Entries));
        Assert.Contains("Discovery", log.Trace);
        transcript.AnswerMode = true;
        Assert.False(transcript.HasContent);
        Assert.False(log.Visible);
        transcript.ActivityMode = true;
        transcript.Detail("Model", "Turn 1", "Started");
        Assert.True(log.ShowActivity);
        Assert.Equal("Turn 1", Assert.Single(log.Activity).Summary);
    }

    [Fact]
    public void ClarificationsAndNewRunsSeparateAdjacentStepsWithoutLosingHistory()
    {
        var transcript = new TranscriptViewModel();
        transcript.Begin();
        transcript.Detail("Model", "Waiting", "Request");
        transcript.Message("SealBot", "Which date?");
        transcript.Message("You", "Tomorrow", MessageKind.User);
        transcript.Detail("Tool", "Replied", "Response");
        transcript.Begin();
        transcript.Detail("Model", null, "Next run");
        transcript.TraceMode = true;
        Assert.Collection(transcript.Entries,
            item => Assert.Contains("Request", Assert.IsType<RunLogViewModel>(item).Trace),
            item => Assert.Equal("Which date?", Assert.IsType<ChatMessage>(item).Text),
            item => Assert.Equal(MessageKind.User, Assert.IsType<ChatMessage>(item).Kind),
            item => Assert.Contains("Response", Assert.IsType<RunLogViewModel>(item).Trace),
            item => Assert.Contains("Next run", Assert.IsType<RunLogViewModel>(item).Trace));
        transcript.Clear();
        Assert.Empty(transcript.Entries);
        Assert.False(transcript.HasContent);
        Assert.True(transcript.TraceMode);
    }
}
