using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;

namespace SealBot;

/// <summary>Keeps messages and timed execution steps in order across display changes.</summary>
internal sealed class TranscriptViewModel : INotifyPropertyChanged
{
    internal void Begin()
    {
        _current = null;
        _clock.Restart();
    }

    internal void Clear()
    {
        _current = null;
        Entries.Clear();
        Changed();
    }

    internal void Message(string author, string message, MessageKind kind = MessageKind.Notice,
        string question = "", bool connecting = false)
    {
        _current = null;
        Entries.Add(new ChatMessage(author, message, kind, question, connecting));
        Changed();
    }

    internal void Detail(string label, string? summary, string description)
    {
        if (_current is null)
        {
            _current = new RunLogViewModel();
            _current.Display(ActivityMode, TraceMode);
            Entries.Add(_current);
        }
        _current.Append(_clock.Elapsed, label, summary, description);
        Changed();
    }

    private void Select(string mode)
    {
        if (_mode == mode)
        {
            return;
        }
        _mode = mode;
        foreach (var group in Entries.OfType<RunLogViewModel>())
        {
            group.Display(ActivityMode, TraceMode);
        }
        Changed();
    }

    private void Changed() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));

    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<object> Entries { get; } = [];
    public bool HasContent => Entries.Any(item => item is ChatMessage or RunLogViewModel { Visible: true });
    public bool AnswerMode
    {
        get => _mode == nameof(AnswerMode);
        set { if (value) Select(nameof(AnswerMode)); }
    }
    public bool ActivityMode
    {
        get => _mode == nameof(ActivityMode);
        set { if (value) Select(nameof(ActivityMode)); }
    }
    public bool TraceMode
    {
        get => _mode == nameof(TraceMode);
        set { if (value) Select(nameof(TraceMode)); }
    }

    private readonly Stopwatch _clock = new();
    private RunLogViewModel? _current;
    private string _mode = nameof(ActivityMode);
}
