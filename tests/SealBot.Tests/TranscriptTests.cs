using Xunit;

namespace SealBot.Tests;

public sealed class TranscriptTests
{
    [Fact]
    public void HiddenTraceDoesNotInvalidateUnchangedBindings()
    {
        var transcript = new TranscriptViewModel();
        transcript.Detail("Tool", null, "Start");
        var log = Assert.IsType<RunLogViewModel>(Assert.Single(transcript.Entries));
        var changes = new List<string?>();
        log.PropertyChanged += (_, args) => changes.Add(args.PropertyName);
        transcript.Detail("Tool", null, "Hidden");
        Assert.Empty(changes);
        transcript.Detail("Tool", "Reading", "Next");
        transcript.Detail("Tool", "Done", "Last");
        Assert.Equal([nameof(log.ShowActivity), nameof(log.Visible)], changes);
        transcript.TraceMode = true;
        Assert.Contains("Hidden", log.Trace);
        Assert.Contains("Last", log.Trace);
    }

    [Fact]
    public void AppendingVisibleEntriesNotifiesTheWindowOnlyWhenContentFirstAppears()
    {
        var transcript = new TranscriptViewModel();
        var changes = new List<string?>();
        transcript.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        transcript.Detail("Model", null, "Trace only");
        Assert.Empty(changes);
        transcript.Detail("Model", "Reading", "First visible step");
        Assert.True(transcript.HasContent);
        transcript.Detail("Tool", "Done", "Last step");
        transcript.Message("SealBot", "Done", MessageKind.Answer);
        transcript.Message("You", "Again", MessageKind.User);
        Assert.Equal(3, transcript.Entries.Count);
        Assert.Equal([nameof(TranscriptViewModel.HasContent)], changes);

        transcript.Clear();
        Assert.False(transcript.HasContent);
        Assert.Equal([nameof(TranscriptViewModel.HasContent), nameof(TranscriptViewModel.HasContent)], changes);
    }

    [Fact]
    public void HiddenGroupsStayHiddenUntilTheModeChangesOrAMessageArrives()
    {
        var transcript = new TranscriptViewModel { AnswerMode = true };
        transcript.Detail("Tool", "Done", "Result");
        Assert.False(transcript.HasContent);
        transcript.ActivityMode = true;
        Assert.True(transcript.HasContent);
        transcript.AnswerMode = true;
        Assert.False(transcript.HasContent);
        transcript.Message("SealBot", "Done", MessageKind.Answer);
        Assert.True(transcript.HasContent);
        transcript.TraceMode = true;
        Assert.True(transcript.HasContent);
    }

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
