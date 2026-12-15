using System.IO;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using SimpleAgent.Hosting;
using Xunit;

namespace SealBot.Tests;

public sealed class TasksTests : IDisposable
{
    [Fact]
    public async Task EditAndCancelOperateOnlyOnTheSelectedTaskAsync()
    {
        IWorkStore store = new WorkStore(Options.Create(new WorkOptions { Root = _root.FullName }));
        store.Create(Example());
        var panel = new TasksViewModel(store, (_, _) => throw new InvalidOperationException());
        Assert.True(panel.Creating);
        panel.Selected = Assert.Single(panel.Items);
        Assert.Equal(0.5, panel.Progress);
        panel.ShowMetrics = true;
        Assert.False(panel.ShowResults);
        Assert.Contains("Cost unknown", panel.Usage);
        Assert.Contains("Limits", panel.Budget);
        panel.ShowMetrics = false;
        Assert.Contains("Receipt", panel.Details);
        await panel.Edit.ExecuteAsync();
        Assert.Equal("Summarize", panel.Pending);
        Assert.False(panel.Resume.CanExecute(null));
        panel.Pending = "Check scope" + Environment.NewLine + "Report";
        await panel.Edit.ExecuteAsync();
        Assert.Equal(3, store.Get("sample").Steps.Length);
        Assert.Equal("Receipt", Assert.Single(store.Get("sample").Results));
        panel.Confirm = _ => false;
        await panel.Cancel.ExecuteAsync();
        Assert.True(panel.Resume.CanExecute(null));
        panel.Confirm = _ => true;
        await panel.Cancel.ExecuteAsync();
        Assert.False(panel.Resume.CanExecute(null));
        Assert.False(panel.Edit.CanExecute(null));
        Assert.Equal(WorkState.Cancelled, store.Get("sample").State);
    }

    [Fact]
    public async Task OnlyCompletedTasksCanExportToANewFileAsync()
    {
        IWorkStore store = new WorkStore(Options.Create(new WorkOptions { Root = _root.FullName }));
        store.Create(Example() with { State = WorkState.Completed, Results = ["Receipt", "Final"] });
        string path = Path.Combine(_root.FullName, "answer.md");
        var panel = new TasksViewModel(store, (_, _) => throw new InvalidOperationException()) { PickOutput = () => path };
        panel.Selected = Assert.Single(panel.Items);
        await panel.Export.ExecuteAsync();
        Assert.Equal("Final", File.ReadAllText(path));
        await File.WriteAllTextAsync(path, "Keep");
        await panel.Export.ExecuteAsync();
        Assert.Equal("Keep", File.ReadAllText(path));
        Assert.False(panel.Resume.CanExecute(null));
        await panel.New.ExecuteAsync();
        Assert.True(panel.PlanOnly);
        Assert.False(panel.Web);
        Assert.False(panel.Start.CanExecute(null));
        panel.Name = "local-task";
        panel.Goal = "Summarize";
        Assert.True(panel.Start.CanExecute(null));
        Assert.False(panel.Export.CanExecute(null));
    }

    [Fact]
    public async Task ClosingTheDeskCancelsItsWorkerAndWaitsForShutdownAsync()
    {
        IWorkStore store = new WorkStore(Options.Create(new WorkOptions { Root = _root.FullName }));
        var worker = new WaitingWorker();
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Services.AddSingleton(store);
        builder.Services.AddSingleton<IWorkEngine>(worker);
        var desk = new TaskDesk(_ => builder.Build());
        await desk.StartAsync(default);
        desk.Model.Name = "study";
        desk.Model.Goal = "Compare";
        var run = desk.Model.Start.ExecuteAsync();
        await worker.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(desk.Model.Idle);
        Assert.False(desk.Model.Start.CanExecute(null));
        await desk.DisposeAsync();
        await run;
        Assert.True(desk.Model.Idle);
        Assert.True(worker.Cancelled);
    }

    [Fact]
    public async Task AnsweringAQuestionLeavesTaskPausedAsync()
    {
        IWorkStore store = new WorkStore(Options.Create(new WorkOptions { Root = _root.FullName }));
        store.Create(Example() with
        {
            State = WorkState.WaitingForInput,
            PendingDraft = new WorkDraft("Draft", new WorkEvidence { Questions = ["Which year?"] }, "Input")
        });
        var panel = new TasksViewModel(store, (_, _) => throw new InvalidOperationException());
        panel.Selected = Assert.Single(panel.Items);
        Assert.False(panel.Resume.CanExecute(null));
        Assert.False(panel.Answer.CanExecute(null));
        Assert.Equal("Which year?", panel.Question);
        panel.Reply = "2024";
        await panel.Answer.ExecuteAsync();
        Assert.True(panel.Resume.CanExecute(null));
        Assert.False(panel.Waiting);
        Assert.Equal("2024", Assert.Single(store.Get("sample").Replies).Answer);
    }

    private static WorkItem Example() => new()
    {
        Name = "sample", Goal = "Check", Model = "fixture", Provider = "responses", Limits = new WorkOptions(),
        Steps = ["Read", "Summarize"], Results = ["Receipt"], State = WorkState.Paused
    };

    public void Dispose() => _root.Delete(true);

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();
}
