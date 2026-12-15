using Microsoft.Extensions.Configuration.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SimpleAgent.Hosting;
using SimpleAgent.OpenAI;
using Xunit;
using static SimpleAgent.Tests.ResponseFrames;

namespace SimpleAgent.Tests;

[Trait("Category", "Integration")]
public sealed class WorkTests : IDisposable
{
    [Fact]
    public async Task PlanningEditingAndResumePreserveReceiptsAcrossHostsAsync()
    {
        var scripted = new ScriptedHandler(PLAN, Complete("one", Message("Evidence 42")));
        using var host = Build(scripted);
        await host.StartAsync();
        var engine = host.Services.GetRequiredService<IWorkEngine>();
        var store = host.Services.GetRequiredService<IWorkStore>();
        var planned = await engine.StartAsync("guide", "Check totals", [], false, true, null, default);
        Assert.Equal(WorkState.Paused, planned.State);
        Assert.Equal(2, planned.Steps.Length);
        Assert.Single(scripted.Requests);
        var paused = await engine.ContinueAsync("guide", false, item =>
        {
            if (item.Requests == 2 && item.State == WorkState.Running && item.Results.Length == 0)
            {
                store.Pause(item.Name);
            }
        }, default);
        Assert.Equal(WorkState.Paused, paused.State);
        Assert.Equal("Evidence 42", Assert.Single(paused.Results));
        Assert.DoesNotContain("web_search", scripted.Requests[1].GetProperty("tools").GetRawText());
        Assert.DoesNotContain("write_report", scripted.Requests[1].ToString());
        var changed = store.Edit("guide", ["Produce the summary"]);
        Assert.Equal(["Compute", "Produce the summary"], changed.Steps.ToArray());
        await host.StopAsync();
        var next = new ScriptedHandler(Complete("two", Message("Final 42")));
        using var resumed = Build(next);
        await resumed.StartAsync();
        var other = resumed.Services.GetRequiredService<IWorkEngine>();
        var result = await other.ContinueAsync("guide", false, null, default);
        Assert.Equal(WorkState.Completed, result.State);
        Assert.Equal(3, result.Requests);
        Assert.Equal(21, result.Tokens);
        Assert.Contains("Evidence 42", Assert.Single(next.Requests).ToString());
        Assert.Equal(["Evidence 42", "Final 42"], result.Results.ToArray());
        await Assert.ThrowsAsync<InvalidOperationException>(() => other.ContinueAsync("guide", false, null, default));
        Assert.Single(next.Requests);
        await resumed.StopAsync();
    }

    [Fact]
    public async Task EnforcesSavedBudgetAndExclusiveExecutionAsync()
    {
        var handler = new ScriptedHandler(PLAN);
        using var host = Build(handler, 1);
        await host.StartAsync();
        var engine = host.Services.GetRequiredService<IWorkEngine>();
        var store = host.Services.GetRequiredService<IWorkStore>();
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            engine.StartAsync("job", "Goal", [], false, false, null, default));
        Assert.Equal(WorkState.Failed, store.Get("job").State);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            engine.StartAsync("job", "Other goal", [], false, false, null, default));
        using (store.Acquire("job"))
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => engine.ContinueAsync("job", true, null, default));
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => engine.ContinueAsync("job", true, null, default));
        Assert.Single(handler.Requests);
        Assert.Equal(WorkState.Cancelled, store.Cancel("job").State);
        await Assert.ThrowsAsync<InvalidOperationException>(() => engine.ContinueAsync("job", false, null, default));
        await host.StopAsync();
    }

    [Fact]
    public async Task ChangedFilesStopBeforeAnotherCallAndExportRequiresFreshPathAsync()
    {
        string file = Path.Combine(_root.FullName, "data.txt");
        await File.WriteAllTextAsync(file, "Original");
        var handler = new ScriptedHandler(PLAN, Complete("done", Message("Ready")));
        using var host = Build(handler);
        await host.StartAsync();
        var engine = host.Services.GetRequiredService<IWorkEngine>();
        var store = host.Services.GetRequiredService<IWorkStore>();
        await engine.StartAsync("job", "Review", [file], false, true, null, default);
        await File.WriteAllTextAsync(file, "Edited");
        await Assert.ThrowsAsync<InvalidDataException>(() => engine.ContinueAsync("job", false, null, default));
        Assert.Single(handler.Requests);
        await File.WriteAllTextAsync(file, "Original");
        store.Edit("job", ["Summarize"]);
        await engine.ContinueAsync("job", false, null, default);
        string output = Path.Combine(_root.FullName, "report.md");
        var export = Command.Parse(["task", "export", "job", output]).Work!;
        await export.ExecuteAsync(host.Services, default);
        Assert.Equal("Ready", File.ReadAllText(output));
        await Assert.ThrowsAsync<IOException>(() => export.ExecuteAsync(host.Services, default));
        await host.StopAsync();
    }

    [Fact]
    public async Task OfflineManagementWorksWithoutModelConfigurationAsync()
    {
        using var host = Composition.Build(Command.Parse(["task", "list"]), new MemoryConfigurationSource(),
            services => services.AddSingleton<IOptions<WorkOptions>>(Options.Create(
                new WorkOptions { Root = _root.FullName })));
        await host.StartAsync();
        Assert.Empty(host.Services.GetRequiredService<IWorkStore>().List());
        Assert.Null(host.Services.GetService<IWorkEngine>());
        await host.StopAsync();
    }

    [Fact]
    public async Task InvalidPlanCanBeRetriedWithoutLosingUsageAsync()
    {
        var scripted = new ScriptedHandler(PLAN.Replace("Compute", ""), PLAN,
            Complete("first", Message("42")), Complete("last", Message("Answer")));
        using var host = Build(scripted);
        await host.StartAsync();
        var engine = host.Services.GetRequiredService<IWorkEngine>();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            engine.StartAsync("guide", "Goal", [], false, false, null, default));
        var result = await engine.ContinueAsync("guide", true, null, default);
        Assert.Equal(WorkState.Completed, result.State);
        Assert.Equal(4, result.Requests);
        Assert.Equal(28, result.Tokens);
        await host.StopAsync();
    }

    [Theory]
    [InlineData("start", "a", "--mcp-config", "bad", "goal")]
    [InlineData("resume", "../bad")]
    [InlineData("edit", "demo")]
    [InlineData("start", "job", "--file", "missing")]
    public void RejectsUnsupportedCommands(params string[] args) =>
        Assert.Throws<ArgumentException>(() => Command.Parse(["task", .. args]));

    [Fact]
    public async Task ReplanIncludesCompletedEvidenceAndWaitsForReviewAsync()
    {
        var scripted = new ScriptedHandler(PLAN, Complete("one", Message("Evidence 42")),
            PLAN.Replace("Compute", "Inspect"));
        using var host = Build(scripted);
        await host.StartAsync();
        var engine = host.Services.GetRequiredService<IWorkEngine>();
        var store = host.Services.GetRequiredService<IWorkStore>();
        await engine.StartAsync("guide", "Goal", [], false, false, item =>
        {
            if (item.Requests == 2 && item.State == WorkState.Running && item.Results.Length == 0)
            {
                store.Pause(item.Name);
            }
        }, default);
        var replanned = await engine.ReplanAsync("guide", null, default);
        Assert.Equal(WorkState.Paused, replanned.State);
        Assert.Equal(["Compute", "Inspect", "Explain"], replanned.Steps.ToArray());
        Assert.Equal("Evidence 42", Assert.Single(replanned.Results));
        Assert.Contains("Evidence 42", scripted.Requests[^1].ToString());
        Assert.Equal(3, scripted.Requests.Count);
        Assert.Equal(3, replanned.Requests);
        await host.StopAsync();
    }

    [Fact]
    public void RecoveryWaitsForTheExecutorLockWithoutCallingTheProvider()
    {
        IWorkStore store = new WorkStore(Options.Create(new WorkOptions { Root = _root.FullName }));
        using (store.Acquire("test"))
        {
            store.Create(new WorkItem
            {
                Name = "test", Goal = "Test", Provider = "responses", Model = "fixture",
                Steps = ["Read", "Write"], Results = ["First"], Limits = new WorkOptions(), Requests = 2,
                State = WorkState.Running
            });
            Assert.Equal(WorkState.Running, Assert.Single(store.List()).State);
        }
        var interrupted = store.Get("test");
        Assert.Equal(WorkState.Paused, interrupted.State);
        Assert.Equal("Interrupted", interrupted.Error);
        Assert.Equal(2, interrupted.Requests);
        Assert.Equal("First", Assert.Single(interrupted.Results));
    }

    private IHost Build(ScriptedHandler handler, int requests = 24) =>
        Composition.Build(Command.Parse(["task", "start", "job", "Goal"]), new MemoryConfigurationSource
        {
            InitialData = new Dictionary<string, string?> { ["OPENAI_API_KEY"] = "fixture" }
        }, services =>
        {
            services.AddSingleton<IModelConnection>(_ => new ModelConnection(handler));
            services.AddSingleton<IOptions<WorkOptions>>(Options.Create(
                new WorkOptions { Root = _root.FullName, MaxRequests = requests }));
        });

    public void Dispose() => _root.Delete(true);

    private const string PLAN = """
        {"id":"plan","status":"completed","object":"response","model":"gpt-5.4-mini",
         "usage":{"input_tokens":5,"output_tokens":2,"total_tokens":7},
         "output":[{"type":"message","role":"assistant","id":"msg_a","status":"completed",
         "content":[{"type":"output_text","text":"{\"steps\":[\"Compute\",\"Explain\"]}","annotations":[]}]}]}
        """;
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();
}
