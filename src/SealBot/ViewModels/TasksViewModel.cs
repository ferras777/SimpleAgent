using System.ComponentModel;
using System.IO;
using SimpleAgent.Hosting;

namespace SealBot;

/// <summary>Controls saved research tasks independently of the current desktop chat.</summary>
internal sealed class TasksViewModel : INotifyPropertyChanged
{
    internal TasksViewModel(IWorkStore store,
        Func<Func<IWorkEngine, Task<WorkItem>>, CancellationToken, Task<WorkItem>> schedule)
    {
        _store = store;
        _schedule = schedule;
        New = new ChatCommand(_ => Select(null), () => Idle);
        Refresh = new ChatCommand(_ => Reload(), () => Idle);
        Attach = new ChatCommand(_ => Pick(), () => Idle && Creating);
        Clear = new ChatCommand(_ => ClearFiles(), () => Idle && Creating && _files.Length > 0);
        Start = new ChatCommand(_ => RunAsync(), () => Idle && Creating
            && !string.IsNullOrWhiteSpace(_goal) && MemoryOptions.IsProfileName(_name.Trim()));
        Resume = new ChatCommand(_ => RunAsync(), () => CanContinue);
        Replan = new ChatCommand(_ => RunAsync(true), () => CanContinue);
        Pause = new ChatCommand(_ => Try(() => Select(_store.Pause(_item!.Name))),
            () => _item?.State is WorkState.Running or WorkState.Planning);
        Cancel = new ChatCommand(_ => Try(CancelTask), () => _item is { } item
            && item.State is not (WorkState.Completed or WorkState.Cancelled));
        Edit = new ChatCommand(_ => Try(EditPending), () => Idle
            && _item?.State is WorkState.Paused or WorkState.Failed);
        Export = new ChatCommand(_ => Try(ExportAnswer), () => Idle && _item?.State == WorkState.Completed);
        Reload();
    }

    private void Pick()
    {
        if (PickFiles?.Invoke() is { Length: > 0 } paths)
        {
            _files = paths;
            Update();
        }
    }

    private void ClearFiles()
    {
        _files = [];
        Update();
    }

    private void CancelTask()
    {
        if (_item is { } item && Confirm?.Invoke("Cancel this task permanently? Completed steps stay on disk.") == true)
        {
            Select(_store.Cancel(item.Name));
            _stop?.Cancel();
        }
    }

    private void EditPending()
    {
        if (_item is not { } item)
        {
            return;
        }
        if (!Editing)
        {
            Pending = string.Join(Environment.NewLine, item.Steps.Skip(item.Results.Length));
            Editing = true;
            return;
        }
        var steps = Pending.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries
            | StringSplitOptions.TrimEntries);
        Select(_store.Edit(item.Name, steps));
        Reload();
    }

    private void ExportAnswer()
    {
        if (PickOutput?.Invoke() is { } path)
        {
            _item!.Export(path);
            Message = $"Saved {Path.GetFileName(path)}";
        }
    }

    private void Select(WorkItem? item)
    {
        _item = item;
        _name = item?.Name ?? string.Empty;
        _goal = item?.Goal ?? string.Empty;
        _files = item?.Files.Select(file => file.Path).ToArray() ?? [];
        Web = item?.Web ?? false;
        PlanOnly = true;
        Editing = false;
        Message = item?.Error == "Interrupted" ? "Interrupted. Resume to retry the unfinished step."
            : item?.Error ?? string.Empty;
        Update();
    }

    private void Reload()
    {
        Try(() =>
        {
            Items = _store.List();
            if (_item is not null)
            {
                Select(Items.FirstOrDefault(item => item.Name == _item.Name));
            }
        });
    }

    private async Task RunAsync(bool replan = false)
    {
        var selected = _item;
        if (replan && Confirm?.Invoke("Use a model request to replace the pending plan for review?") != true)
        {
            return;
        }
        string name = _name.Trim();
        string goal = _goal.Trim();
        string[] files = _files;
        bool web = Web;
        bool planOnly = PlanOnly;
        var ui = SynchronizationContext.Current;
        using var stop = new CancellationTokenSource();
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _stop = stop;
        _running = finished.Task;
        Message = "Starting…";
        Update();
        void Show(WorkItem item)
        {
            if (ui is null)
            {
                Select(item);
            }
            else
            {
                ui.Send(_ => Select(item), null);
            }
        }
        string? failure = null;
        try
        {
            var result = await _schedule(engine => selected is null
                ? engine.StartAsync(name, goal, files, web, planOnly, Show, stop.Token)
                : replan ? engine.ReplanAsync(name, Show, stop.Token)
                : engine.ContinueAsync(name, selected.State == WorkState.Failed, Show, stop.Token), stop.Token);
            Select(result);
        }
        catch (Exception ex)
        {
            failure = ex is OperationCanceledException ? "Execution stopped." : ex.Message;
        }
        finally
        {
            _stop = null;
            _running = null;
            Reload();
            if (failure is not null)
            {
                Message = failure;
            }
            Update();
            finished.TrySetResult();
        }
    }

    internal Task StopAsync()
    {
        _stop?.Cancel();
        return _running ?? Task.CompletedTask;
    }

    private void Try(Action action)
    {
        Message = string.Empty;
        try
        {
            action();
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException
            or ArgumentException or InvalidDataException or KeyNotFoundException or System.Text.Json.JsonException)
        {
            Message = ex.Message;
        }
        Update();
    }

    private void Update()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
        foreach (var command in new[] { New, Refresh, Attach, Clear, Start, Resume, Replan, Pause, Cancel,
                     Edit, Export })
        {
            command.Refresh();
        }
    }

    internal Func<string[]>? PickFiles { get; set; }
    internal Func<string?>? PickOutput { get; set; }
    internal Func<string, bool>? Confirm { get; set; }
    public event PropertyChangedEventHandler? PropertyChanged;
    public ChatCommand New { get; }
    public ChatCommand Refresh { get; }
    public ChatCommand Attach { get; }
    public ChatCommand Clear { get; }
    public ChatCommand Start { get; }
    public ChatCommand Replan { get; }
    public ChatCommand Resume { get; }
    public ChatCommand Pause { get; }
    public ChatCommand Cancel { get; }
    public ChatCommand Edit { get; }
    public ChatCommand Export { get; }
    private bool CanContinue => Idle && !Editing && _item?.State is WorkState.Paused or WorkState.Failed;
    public bool Idle => _running is null;
    public bool Creating => _item is null;
    public bool Inspecting => !Creating;
    public bool Editing { get; private set; }
    public string EditLabel => Editing ? "Save steps" : "Edit plan";
    public string ResumeLabel => _item?.State == WorkState.Failed ? "Retry" : "Resume";
    public bool Web { get; set; }
    public bool PlanOnly { get; set; } = true;
    public string Pending { get; set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public string FileNames => _files.Length == 0
        ? "No files selected" : string.Join(", ", _files.Select(Path.GetFileName));
    public string Sources => (Web ? "Web enabled · " : "Web off · ") + FileNames;
    public string Status => _item is null ? "New task" : $"{_item.State} · {_item.Results.Length}/{_item.Steps.Length}";
    public double Progress => _item is { Steps.Length: > 0 } item ? (double)item.Results.Length / item.Steps.Length : 0;
    public string Usage => _item is null ? string.Empty
        : $"{_item.Requests} requests · {_item.Tools} tool calls · {_item.Tokens:N0} tokens";
    public string Details => _item is null ? string.Empty : string.Join("\n\n",
        _item.Steps.Select((step, index) => index < _item.Results.Length
            ? $"✓  {index + 1}. {step}\n{_item.Results[index]}"
            : $"{(_item.Active && index == _item.Results.Length ? "●" : "○")}  {index + 1}. {step}"));
    public IReadOnlyList<WorkItem> Items { get; private set; } = [];

    public WorkItem? Selected
    {
        get => _item;
        set
        {
            if (Idle && value is not null && value != _item)
            {
                Select(value);
            }
        }
    }

    public string Name
    {
        get => _name;
        set
        {
            _name = value;
            Start.Refresh();
        }
    }

    public string Goal
    {
        get => _goal;
        set
        {
            _goal = value;
            Start.Refresh();
        }
    }

    private readonly IWorkStore _store;
    private readonly Func<Func<IWorkEngine, Task<WorkItem>>, CancellationToken, Task<WorkItem>> _schedule;
    private string _name = string.Empty;
    private string _goal = string.Empty;
    private string[] _files = [];
    private WorkItem? _item;
    private Task? _running;
    private CancellationTokenSource? _stop;
}
