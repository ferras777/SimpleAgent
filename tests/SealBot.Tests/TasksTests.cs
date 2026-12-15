using System.IO;
using Microsoft.Extensions.Options;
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
        var panel = new TasksViewModel(store, _ => throw new InvalidOperationException());
        Assert.True(panel.Creating);
        panel.Selected = Assert.Single(panel.Items);
        Assert.Equal(0.5, panel.Progress);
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
        var panel = new TasksViewModel(store, _ => throw new InvalidOperationException()) { PickOutput = () => path };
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

    private static WorkItem Example() => new()
    {
        Name = "sample", Goal = "Check", Model = "fixture", Provider = "responses", Limits = new WorkOptions(),
        Steps = ["Read", "Summarize"], Results = ["Receipt"], State = WorkState.Paused
    };

    public void Dispose() => _root.Delete(true);

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();
}
