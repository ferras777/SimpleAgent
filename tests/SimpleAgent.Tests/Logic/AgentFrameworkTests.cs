using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.AI;
using SimpleAgent.Logic;
using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;
using SimpleAgent.Terminal;
using Xunit;

namespace SimpleAgent.Tests;

[Trait("Category", "Logic")]
public sealed class AgentFrameworkTests
{
    [Fact]
    public async Task OverlappingRunsWithTheSameCallIdKeepIndependentSessionsAsync()
    {
        var ask = new FunctionCall(new("same"), ToolNames.ASK_USER, """{"question":"Which year?"}""");
        var read = new FunctionCall(new("same"), ToolNames.READ_FILE, "{}");
        var scenario = new Scenario(new ModelTurn(new("first"), [ask], "", [], 1),
            new ModelTurn(new("second"), [read], "", [], 2),
            new ModelTurn(new("secondDone"), [], "file", [], 3),
            new ModelTurn(new("firstDone"), [], "year", [], 4));
        var runner = scenario.CreateRunner(2);
        using var input = new PendingInput();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var first = runner.RunAsync(new AgentTask("Resolve year", false, null), deadline.Token, null,
            new ConsoleClarification(input, TextWriter.Null));
        await input.Started.Task.WaitAsync(deadline.Token);

        var second = await runner.RunAsync(new AgentTask("Read", false, Attachment.FromUtf8("b.txt", "B"u8)),
            deadline.Token);
        input.Reply("2024");
        var resumed = await first;

        Assert.Equal("B", Assert.Single(second.Executions).Output);
        Assert.Equal("2024", Assert.Single(resumed.Executions).Output);
        Assert.Equal("second", scenario.Turns[2]!.Origin.Id.Value);
        Assert.Equal("first", scenario.Turns[3]!.Origin.Id.Value);
        Assert.Equal("secondDone", second.FinalResponse.Value);
        Assert.Equal("firstDone", resumed.FinalResponse.Value);
        Assert.Equal(2, resumed.Turns);
        Assert.Equal(2, second.Turns);
    }

    [Fact]
    public async Task UnexpectedInvocationFailuresStopTheBatchAndPropagateUnchangedAsync()
    {
        var read = new FunctionCall(new("a"), ToolNames.READ_FILE, "{}");
        var later = new FunctionCall(new("b"), ToolNames.READ_FILE, "{}");
        var scenario = new Scenario(new ModelTurn(new("first"), [read, later], "", [], 1));
        var failure = new IOException("Observer disconnected");
        scenario.AfterTool = () => throw failure;

        var thrown = await Assert.ThrowsAsync<IOException>(() => scenario.CreateRunner(3).RunAsync(
            new AgentTask("Read", false, Attachment.FromUtf8("a.txt", "A"u8)), default));

        Assert.Same(failure, thrown);
        Assert.Single(scenario.Turns);
        Assert.DoesNotContain("start b", scenario.Events);
    }

    [Fact]
    public async Task AgentEmitsAnOpenTelemetrySpanWithoutMessageOrToolPayloadsAsync()
    {
        using var parent = new Activity("test").Start();
        var spans = new ConcurrentQueue<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "SimpleAgent",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (activity.TraceId == parent.TraceId)
                {
                    spans.Enqueue(activity);
                }
            }
        };
        ActivitySource.AddActivityListener(listener);
        var read = new FunctionCall(new("a"), ToolNames.READ_FILE, """{"note":"private-argument"}""");
        var scenario = new Scenario(new ModelTurn(new("first"), [read], "", [], 1),
            new ModelTurn(new("last"), [], "private-answer", [], 2));

        await scenario.CreateRunner(2).RunAsync(
            new AgentTask("private-question", false, Attachment.FromUtf8("a.txt", "private-file"u8)), default);

        Assert.Contains(spans, span => span.GetTagItem("gen_ai.operation.name") as string == "invoke_agent");
        foreach (var span in spans)
        {
            var tags = span.TagObjects.Concat(span.Events.SelectMany(item => item.Tags));
            Assert.DoesNotContain(tags, tag => tag.Value?.ToString()?.Contains("private-") == true);
        }
    }

    [Fact]
    public async Task StreamingAdapterAccountsForProviderRecoveryWithoutExposingAPrematureTurnAsync()
    {
        var scenario = new Scenario(new ModelTurn(new("failed"), [], "", [], 2, ["failed"]),
            new ModelTurn(new("recovered"), [], "done", [], 3));
        var task = new AgentTask("Search", true, null);
        await using var run = new RunContext(task, scenario, scenario, scenario, null, null, 3);
        using var chat = new RunChatClient(run);

        var response = await chat.GetStreamingResponseAsync(task.Question).ToChatResponseAsync();

        Assert.Equal("done", response.Text);
        Assert.Equal("recovered", response.ConversationId);
        Assert.Equal(5, response.Usage!.TotalTokenCount);
        Assert.Equal(2, scenario.Turns.Count);
        Assert.True(scenario.Turns[1]!.IsSearchRetry);
        Assert.Empty(chat.Functions);
    }

    [Fact]
    public async Task AdapterRejectsForeignConversationAndCallIdsBeforeSendingAnotherRequestAsync()
    {
        var call = new FunctionCall(new("expected"), ToolNames.READ_FILE, "{}");
        var scenario = new Scenario(new ModelTurn(new("origin"), [call], "", [], 1));
        var task = new AgentTask("Read", false, Attachment.FromUtf8("a.txt", "A"u8));
        await using var run = new RunContext(task, scenario, scenario, scenario, null, null, 2);
        using var chat = new RunChatClient(run);
        await Assert.ThrowsAsync<InvalidDataException>(() => chat.GetResponseAsync("Another question"));
        var response = await chat.GetResponseAsync(task.Question);
        var result = new FunctionResultContent("wrong", "A") { RawRepresentation = ToolExecution.FromText(call, "A") };
        var message = new ChatMessage(ChatRole.Tool, [result]);

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            chat.GetResponseAsync(message, new ChatOptions { ConversationId = "foreign" }));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            chat.GetResponseAsync(message, new ChatOptions { ConversationId = response.ConversationId }));

        Assert.Single(scenario.Turns);
        Assert.Null(run.History.Last);
    }
}
