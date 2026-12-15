using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tables;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;
using SimpleAgent.Tools;
using Xunit;
using static SimpleAgent.Tests.ResponseFrames;

namespace SimpleAgent.Tests;

[Trait("Category", "Logic")]
public sealed class ToolDispatchTests
{
    [Theory]
    [InlineData(5)]
    [InlineData(null)]
    public async Task TokenBudgetStopsBeforeAnySideEffectAsync(int? tokens)
    {
        var remote = new RecordingExternalTools("send");
        var task = new AgentTask("Send", false, null).WithExternalTools(remote.Definitions);
        var call = new FunctionCall(new("a"), "send", "{}");
        var scenario = new Scenario(new ModelTurn(new("first"), [call], "", [], tokens));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            scenario.CreateRunner(3, maxTokens: 5).RunAsync(task, default, remote));
        Assert.Empty(remote.Calls);
        Assert.Single(scenario.Turns);
    }

    [Fact]
    public async Task DeniedOperationKeepsItsPositionAmongLocalResultsAsync()
    {
        var remote = new RecordingExternalTools("send", true);
        var task = new AgentTask("Send", false, null).WithExternalTools(remote.Definitions);
        var scenario = Batch(new FunctionCall(new("a"), ToolNames.CALCULATOR,
            """{"operation":"add","left":1,"right":1}"""), new FunctionCall(new("b"), "send", "{}"));
        var result = await scenario.CreateRunner(2, new LocalTools()).RunAsync(task, default, remote);
        Assert.Empty(remote.Calls);
        Assert.Equal("a", result.Executions[0].Call.Id.Value);
        Assert.Null(result.Executions[0].Error);
        Assert.Equal("b", result.Executions[1].Call.Id.Value);
        Assert.Contains("approve", result.Executions[1].Error);
    }

    [Theory]
    [InlineData("yes", true)]
    [InlineData("no", false)]
    [InlineData(null, false)]
    public async Task RequiresOneDecisionPerExternalCallAsync(string? input, bool allow)
    {
        var remote = new RecordingExternalTools("send", true);
        var task = new AgentTask("Send", false, null).WithExternalTools(remote.Definitions);
        var scenario = Batch(new FunctionCall(new("a"), "send", """{"number":42}"""),
            new FunctionCall(new("b"), "send", "{}"));
        using var output = new StringWriter();
        using var reader = new StringReader(input ?? "");
        var channel = input is null ? null : new Terminal.ConsoleClarification(reader, output);
        var result = await scenario.CreateRunner(2).RunAsync(task, default, remote, channel);
        Assert.Equal(allow ? 1 : 0, remote.Calls.Count);
        Assert.Equal(allow, result.Executions[0].Error is null);
        Assert.Contains("approve", result.Executions[1].Error);
        if (input is not null)
        {
            Assert.Contains("42", output.ToString());
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task OnlyAnAuthorizedLocalReportCanReachTheWriterAsync(bool export, bool external)
    {
        var task = new AgentTask("Summarize", false, Attachment.FromUtf8("note.txt", "notes"u8), exportReport: export);
        if (external)
        {
            task = task.WithExternalTools([new ExternalToolDefinition(ToolNames.WRITE_REPORT, "Remote report", "{}")]);
        }

        var writer = new RecordingReportWriter();
        var report = new FunctionCall(new("save"), ToolNames.WRITE_REPORT, """{"markdown":"hello"}""");
        var read = new FunctionCall(new("read"), ToolNames.READ_FILE, "{}");
        var scenario = Batch(report, read);
        var runner = scenario.CreateRunner(2, new LocalTools(reports: writer));

        var result = await runner.RunAsync(task, default);

        if (export)
        {
            Assert.Equal("hello", Assert.Single(writer.Reports));
            Assert.Null(result.Executions[0].Error);
        }
        else
        {
            Assert.Empty(writer.Reports);
            Assert.NotNull(result.Executions[0].Error);
        }
        var outputs = scenario.Turns[1]!.Outputs;
        Assert.Equal(report, outputs[0].Call);
        Assert.Same(result.Executions[0], outputs[0]);
        Assert.Equal(read, outputs[1].Call);
        Assert.Equal("notes", outputs[1].Output);
        Assert.Equal(["turn 1", "batch", "start save", "end save", "start read", "end read", "turn 2", "done"],
            scenario.Events);
    }

    [Theory]
    [InlineData(ToolNames.WEB)]
    [InlineData(ToolNames.ASK_USER)]
    [InlineData("unknown_function")]
    [InlineData("READ_FILE")]
    public async Task HostedSearchAndUnlistedFunctionsNeverReachLocalToolsAsync(string name)
    {
        var task = new AgentTask("Read", true, Attachment.FromUtf8("note.txt", "notes"u8));
        var call = new FunctionCall(new("invalid"), name, "{}");
        var scenario = Batch(call);

        var result = await scenario.CreateRunner(2).RunAsync(task, default);

        var failure = Assert.Single(result.Executions);
        Assert.Equal(call, failure.Call);
        Assert.NotNull(failure.Error);
    }

    [Theory]
    [InlineData(ToolNames.WRITE_REPORT)]
    [InlineData(ToolNames.OPEN_DOCUMENT)]
    [InlineData(ToolNames.WEB)]
    public async Task ExternalNameUsesOnlyItsDeclaredExecutorAndSchemaAsync(string name)
    {
        var writer = new RecordingReportWriter();
        var remote = new RecordingExternalTools(name);
        var task = new AgentTask("Send https://example.org/report.pdf", false, null)
            .WithExternalTools(remote.Definitions);
        var model = new ScriptedHandler(
            Complete("batch", Call("send", name, """{"markdown":"hello"}""")),
            Complete("done", Message("Done")));
        using var session = new Session(model, reports: writer);

        var result = await session.Runner.RunAsync(task, default, remote);

        Assert.Empty(writer.Reports);
        Assert.Equal("send", Assert.Single(remote.Calls).Id.Value);
        Assert.Equal("remote", Assert.Single(result.Executions).Output);
        var request = model.Requests[0];
        Assert.False(request.TryGetProperty("tool_choice", out _));
        Assert.False(request.TryGetProperty("max_tool_calls", out _));
        var schema = request.GetProperty("tools").EnumerateArray()
            .Single(tool => tool.GetProperty("name").GetString() == name);
        Assert.Equal(remote.Definitions[0].Description, schema.GetProperty("description").GetString());
        Assert.False(schema.GetProperty("strict").GetBoolean());
    }

    [Fact]
    public async Task UnrelatedExternalSessionCannotHandleAnAdvertisedNameAsync()
    {
        var remote = new RecordingExternalTools("other");
        var task = new AgentTask("Send", false, null)
            .WithExternalTools([new ExternalToolDefinition("send", "Send", "{}")]);
        var scenario = Batch(new FunctionCall(new("request"), "send", "{}"));

        var result = await scenario.CreateRunner(2).RunAsync(task, default, remote);

        Assert.Empty(remote.Calls);
        Assert.NotNull(Assert.Single(result.Executions).Error);
    }

    [Fact]
    public async Task SelectedFileEnablesItsReaderOnlyOnTheNextTurnAsync()
    {
        var table = Attachment.FromSheets("orders.csv", [new TableSheet("CSV", [["Orders"]])]);
        var text = Attachment.FromUtf8("note.txt", "notes"u8);
        var task = AgentTask.ForChat("Read", [table, text], null);
        var select = new FunctionCall(new("select"), ToolNames.SELECT_ATTACHMENT, """{"number":2}""");
        var early = new FunctionCall(new("early"), ToolNames.READ_FILE, "{}");
        var read = new FunctionCall(new("read"), ToolNames.READ_FILE, "{}");
        var scenario = new Scenario(new ModelTurn(new("batch"), [select, early], "", [], 1),
            new ModelTurn(new("next"), [read], "", [], 1), new ModelTurn(new("done"), [], "Done", [], 1));

        var result = await scenario.CreateRunner(3, new LocalTools()).RunAsync(task, default);

        Assert.Equal(2, result.Executions[0].FileNumber);
        Assert.Contains("disabled", result.Executions[1].Error);
        Assert.Equal("notes", result.Executions[2].Output);
    }

    [Fact]
    public async Task FileSelectionPreservesAnExistingExternalBindingAsync()
    {
        var table = Attachment.FromSheets("orders.csv", [new TableSheet("CSV", [["Orders"]])]);
        var text = Attachment.FromUtf8("note.txt", "private"u8);
        var remote = new RecordingExternalTools(ToolNames.READ_FILE);
        var task = AgentTask.ForChat("Read", [table, text], null).WithExternalTools(remote.Definitions);
        var model = new ScriptedHandler(
            Complete("switch", Call("select", ToolNames.SELECT_ATTACHMENT, """{"number":2}""")),
            Complete("read", Call("read", ToolNames.READ_FILE, "{}")), Complete("done", Message("Done")));
        using var session = new Session(model);

        var result = await session.Runner.RunAsync(task, default, remote);

        Assert.Equal("remote", result.Executions[1].Output);
        Assert.Single(remote.Calls);
        var schema = model.Requests[1].GetProperty("tools").EnumerateArray()
            .Single(tool => tool.TryGetProperty("name", out var name) && name.GetString() == ToolNames.READ_FILE);
        Assert.Equal(remote.Definitions[0].Description, schema.GetProperty("description").GetString());
    }

    [Theory]
    [InlineData(ToolNames.TABLE_LIST)]
    [InlineData(ToolNames.TABLE_READ)]
    public void AttachedTablesKeepExternalNamesUniqueAndEnableOtherReaders(string name)
    {
        var text = Attachment.FromUtf8("note.txt", "notes"u8);
        var table = Attachment.FromSheets("orders.csv", [new TableSheet("CSV", [["Orders"]])]);
        var remote = new RecordingExternalTools(name);
        var task = AgentTask.ForChat("Read", [text, table], null).WithExternalTools(remote.Definitions);

        var turn = new AttachmentAllowance(true).PrepareTurn(task);

        Assert.Single(turn.Tools, tool => tool == name);
        Assert.False(turn.OffersBuiltInTool(name));
        Assert.True(turn.OffersBuiltInTool(ToolNames.TABLE_QUERY));
        Assert.False(task.OffersBuiltInTool(ToolNames.TABLE_QUERY));
    }

    private static Scenario Batch(params FunctionCall[] calls) =>
        new(new ModelTurn(new("batch"), calls, "", [], 1), new ModelTurn(new("done"), [], "Done", [], 1));
}
